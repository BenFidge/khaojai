targetScope = 'resourceGroup'

// Public key fingerprints mapped to Unix expiry seconds. No shared API credentials.

param approvedDevices object = {}
@minValue(0)
@maxValue(10000000)
param monthlyBudgetMicroUsd int = 10000000
var active = !empty(approvedDevices)

var location = 'southeastasia'
var suffix = uniqueString(resourceGroup().id)
var appName = 'khaojai-api-${suffix}'
var tags = { application: 'KhaoJai', environment: 'pilot' }

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'khaojai-api'
  location: location
  tags: tags
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: 'kj${suffix}'
  location: location
  tags: tags
  kind: 'StorageV2'
  sku: { name: 'Standard_LRS' }
  properties: {
    accessTier: 'Hot'
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    supportsHttpsTrafficOnly: true
    minimumTlsVersion: 'TLS1_2'
  }
  resource blobs 'blobServices' = {
    name: 'default'
    resource quotas 'containers' = {
      name: 'pilot-quotas'
      properties: { publicAccess: 'None' }
    }
    resource packages 'containers' = {
      name: 'packages'
      properties: { publicAccess: 'None' }
    }
  }
}

// Host secret storage and OneDeploy both use this account. No queue or table bindings.
resource blobOwner 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, identity.id, 'blob-owner')
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions','b7e6dc6d-f1e8-4753-8033-0f276bb0955b')
    principalId: identity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: 'kj-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: { family: 'A', name: 'standard' }
    tenantId: tenant().tenantId
    enableRbacAuthorization: true
    softDeleteRetentionInDays: 7
  }
}

resource readSecrets 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: vault
  name: guid(vault.id,identity.id,'secrets-user')
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions','4633458b-17de-408a-b874-0445c86b69e6')
    principalId: identity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

var services = [
  { kind: 'TextTranslation', name: 'translator' }
  { kind: 'SpeechServices', name: 'speech' }
]
resource cognitive 'Microsoft.CognitiveServices/accounts@2024-10-01' = [for service in services: {
  name: 'kj-${service.name}-${suffix}'
  kind: service.kind
  location: location
  tags: tags
  sku: { name: 'F0' }
  properties: {}
}]

resource keys 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = [for (service,i) in services: {
  parent: vault
  name: '${service.name}-key'
  properties: { value: cognitive[i].listKeys().key1 }
}]

resource openai 'Microsoft.CognitiveServices/accounts@2024-10-01' = {
  name: 'kj-lessons-${suffix}'
  location: location
  tags: tags
  kind: 'OpenAI'
  sku: { name: 'S0' }
  properties: {
    customSubDomainName: 'kj-lessons-${suffix}'
    disableLocalAuth: true
  }
}

resource model 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: openai
  name: 'gpt-5.4-mini'
  sku: { name: 'GlobalStandard', capacity: 100 }
  properties: {
    model: { format: 'OpenAI', name: 'gpt-5.4-mini', version: '2026-03-17' }
    versionUpgradeOption: 'NoAutoUpgrade'
  }
}

resource inference 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: openai
  name: guid(openai.id,identity.id,'inference')
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions','5e0bd9bd-7b93-4f28-af87-19fc36ad61bd')
    principalId: identity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'khaojai-flex'
  location: location
  tags: tags
  kind: 'functionapp'
  sku: { tier: 'FlexConsumption', name: 'FC1' }
  properties: { reserved: true }
}

resource api 'Microsoft.Web/sites@2024-04-01' = {
  name: appName
  location: location
  tags: tags
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identity.id}': {} }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    keyVaultReferenceIdentity: identity.id
    functionAppConfig: {
      runtime: { name: 'dotnet-isolated', version: '10.0' }
      scaleAndConcurrency: {
        maximumInstanceCount: 40
        instanceMemoryMB: 512
      }
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${storage.properties.primaryEndpoints.blob}${storage::blobs::packages.name}'
          authentication: {
            type: 'UserAssignedIdentity'
            userAssignedIdentityResourceId: identity.id
          }
        }
      }
    }
    siteConfig: {
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      appSettings: [
        { name: 'AzureWebJobsStorage__accountName', value: storage.name }
        { name: 'AzureWebJobsStorage__credential', value: 'managedidentity' }
        { name: 'AzureWebJobsStorage__clientId', value: identity.properties.clientId }
        { name: 'KHAOJAI_REGION', value: location }
        { name: 'KHAOJAI_ENABLE', value: active ? 'yes' : 'no' }
        { name: 'KHAOJAI_INSTALLATIONS', value: string(approvedDevices) }
        { name: 'KHAOJAI_OPENAI_ACCOUNT', value: openai.name }
        { name: 'KHAOJAI_BUDGET_MICRO_USD', value: string(monthlyBudgetMicroUsd) }
        { name: 'KHAOJAI_TRANSLATION_MICRO_USD', value: '0' }
        { name: 'KHAOJAI_SPEECH_MICRO_USD', value: '0' }
        { name: 'KHAOJAI_CALL_LIMIT', value: active ? '20000' : '0' }
        { name: 'KHAOJAI_REUSE_SECONDS', value: '2592000' }
        { name: 'KHAOJAI_TRANSLATOR_KEY', value: '@Microsoft.KeyVault(SecretUri=${vault.properties.vaultUri}secrets/translator-key)' }
        { name: 'KHAOJAI_SPEECH_KEY', value: '@Microsoft.KeyVault(SecretUri=${vault.properties.vaultUri}secrets/speech-key)' }
      ]
    }
  }
  dependsOn: [blobOwner, readSecrets, keys, storage::blobs::quotas, inference, model]
}

resource basicAuth 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = [for channel in ['ftp','scm']: {
  parent: api
  name: channel
  properties: { allow: false }
}]

output apiName string = api.name
output origin string = 'https://${api.properties.defaultHostName}'
