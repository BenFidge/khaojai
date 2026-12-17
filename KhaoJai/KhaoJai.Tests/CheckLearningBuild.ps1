$ErrorActionPreference = "Stop"
foreach ($config in "Debug","Release") {
    foreach ($project in "App","Core") {
        $path = if ($project -eq "App") {
            "KhaoJai.App/bin/$config/net11.0-ios/iossimulator-x64/KhaoJai.App.dll"
        } else {
            "KhaoJai.Core/bin/$config/net11.0/KhaoJai.Core.dll"
        }
        $file = [System.IO.File]::OpenRead((Resolve-Path $path))
        try {
            $pe = [System.Reflection.PortableExecutable.PEReader]::new($file)
            $reader = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
            $types = foreach ($handle in $reader.TypeDefinitions) {
                $reader.GetString($reader.GetTypeDefinition($handle).Name)
            }
            $checks = if ($project -eq "App") {
                "Construction","SimulatedPractice","Invitation","DestinationPage","ConstructionPage","MotionFixture"
            } else { "DestinationPattern","ContextLessons","InkPlayback","PenSample" }
            foreach ($type in $checks) {
                $present = $types -ccontains $type
                "$config $project $type present=$present"
                if ($present -ne ($config -eq "Debug")) { throw "Unexpected $type in $path" }
            }
        } finally {
            $pe.Dispose()
            $file.Dispose()
        }
    }
}

