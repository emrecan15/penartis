import {readFileSync,writeFileSync,copyFileSync,readdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const ico=readFileSync('../src/penartis/Resources/penartis.ico');
const start=ico.readUInt32LE(18);
const mark=ico.subarray(start,start+ico.readUInt32LE(14));
if(mark.readUInt32BE(0)!==0x89504e47 || mark.readUInt32BE(16)!==256)throw Error('Expected 256px PNG in ICO');
writeFileSync('public/mark.png',mark);
const store='../artifacts/marketing/store';
const takes={store:readdirSync(store).filter(p=>/^0[1-8]-.*\.png$/.test(p)).sort()};
if(takes.store.length!==8) throw Error('Expected eight stills');
for(const p of takes.store)copyFileSync(store+'/'+p,'public/'+p);
for(const id of ['draw','shapes','present','boards','style']){
  takes[id]=JSON.parse(readFileSync('public/'+id+'.json'));
  if(takes[id].length!==480) throw Error('Incomplete take: '+id);
}
writeFileSync('src/takes.json',JSON.stringify(takes));
