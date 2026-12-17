// Run from KhaoJai.Core. Parse literal data only. Never execute the prototype.
import { readFileSync } from 'node:fs'
import { createHash } from 'node:crypto'
const html = readFileSync('../Reference/index.html','utf8').replaceAll('\r','')
function between(a,b) {
    const start = html.indexOf(a) + a.length
    return html.slice(start, html.indexOf(b,start))
}
const focus = JSON.parse(between('const focus=', '\n'))
const words = JSON.parse(between('const words=', ',raw='))
const topics = JSON.parse(between(',raw=', ',alphabet='))
const alphabet = JSON.parse(between(',alphabet=', '\n'))
const lines = []
function add(...row) {
    if (row.some(x => !x || /[\t\n]/.test(x))) throw Error(row)
    lines.push(row.join('\t').replaceAll('_',' '))
}
alphabet.forEach(row => add('letter', ...row))
words.forEach((word,i) => add('rank',i+1,word))
focus.push(...'วันจันทร์ วันอังคาร วันพุธ วันพฤหัสบดี วันศุกร์ วันเสาร์ วันอาทิตย์ มกราคม กุมภาพันธ์ มีนาคม เมษายน พฤษภาคม มิถุนายน กรกฎาคม สิงหาคม กันยายน ตุลาคม พฤศจิกายน ธันวาคม ศูนย์ เดียว หนึ่ง สอง สาม สี่ ห้า หก เจ็ด แปด เก้า สิบ เอ็ด ยี่สิบ ร้อย พัน หมื่น แสน ล้าน'.split(' '))
let i=0
for (const [topic, examples] of Object.entries(topics)) {
    for (const [en,parts] of examples) {
        const target=focus[i++]
        if (!parts.some(([w])=>w===target)) throw Error(target+' '+en)
        add('example/'+String(i).padStart(3,'0'),topic,target,en,...parts.flat())
    }
}
if (i!==focus.length) throw Error('Focus count')
for (const [type,end] of [['grammar','const system'],['system','page.innerHTML']]) {
    const notes=JSON.parse(between('const '+type+'=',end).replaceAll("'",'"'))
    notes.forEach(row=>add(type,...row))
}
const data=lines.join('\n')+'\n'
// Never reassign a published ID by importing a reordered prototype.
if (readFileSync('Reference.tsv','utf8').replaceAll('\r','') !== data)
    throw Error('Reconcile changed rows and stable IDs manually before updating the digest.')
console.log(i, createHash('sha256').update(data).digest('hex'))

