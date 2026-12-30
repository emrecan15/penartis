import {readFileSync, statSync, readdirSync, writeFileSync} from 'node:fs';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const out='../artifacts/marketing/';
const probe='node_modules/@remotion/compositor-win32-x64-msvc/ffprobe.exe';
function video(file,codec,width,fps,duration,store=false){
  const path=out+file;
  const {streams,format}=JSON.parse(execFileSync(probe,['-v','error','-show_streams','-show_format','-of','json',path]));
  const [v,a]=streams;
  assert.deepEqual([v.codec_name,v.width,v.height,v.r_frame_rate],[codec,width,width*9/16,fps+'/1'], file);
  assert(Math.abs(Number(format.duration)-duration)<.1,file);
  if(codec==='h264')assert.equal(Number(v.nb_frames),duration*fps,file);
  if(store){
    // The bundled ffprobe returns numeric H.264 High and AAC-LC profile IDs.
    assert.deepEqual([v.profile,v.pix_fmt,a.codec_name,a.profile,a.channels,a.sample_rate],['100','yuv420p','aac','1',2,'48000']);
    assert(Math.abs(Number(v.bit_rate)-50e6)<1e6,file);
    assert(statSync(path).size<2e9);
  }else assert.equal(streams.length,1);
  console.log(file,format.duration,format.size);
}
function png(file){
  const b=readFileSync(out+file);
  assert.equal(b.readUInt32BE(0),0x89504e47);
  assert.deepEqual([b.readUInt32BE(16),b.readUInt32BE(20)],[1920,1080]);
  assert(b.length<50e6);
}
const demos={draw:'Draw anywhere',shapes:'Shapes and lasso',present:'Presentation tools',boards:'Boards',style:'Personalization'};
for(const name of Object.keys(demos)){
  video('originals/'+name+'.mp4','h264',1920,60,8);
  video('clips/'+name+'.mp4','h264',1440,30,8);
  video('clips/'+name+'.webm','vp9',1440,30,8);
}
const images=readdirSync(out+'store').filter(x=>/^0[1-8]-[a-z-]+\.png$/.test(x)).sort();
assert.equal(images.length,8);
for(const p of images)png('store/'+p);
if(!process.argv.includes('--captures')){
  video('penartis.mp4','h264',1920,60,48);
  video('penartis-store.mp4','h264',1920,60,48,true);
  png('thumbnail.png');
  const cards=readdirSync(out+'posters').filter(x=>x.endsWith('.png'));
  assert.deepEqual(cards.sort(),images);
  for(const p of cards)png('posters/'+p);
  writeFileSync(out+'index.html',gallery());
}
console.log('Checks passed');

function gallery(){
  return `<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Penartis · Media</title>
<style>
body{max-width:1100px;margin:auto;padding:3vw;background:#17181c;color:#f5f3ed;font:16px/1.6 "Segoe UI",sans-serif}
h1,h2{letter-spacing:-.035em;margin:1.5em 0 .4em}h1{margin-top:0}
video,img{display:block;width:100%;border-radius:12px;outline:1px solid #41434a;margin-bottom:12px}
a{color:#f2b66d;margin-right:18px;text-underline-offset:4px}a:hover{color:white}
section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,420px),1fr));gap:30px}
</style>
<h1>Penartis · Screen Pen</h1>
<video controls playsinline poster="thumbnail.png" src="penartis.mp4" preload="none"></video>
<a href="penartis.mp4">Silent master</a><a href="penartis-store.mp4">Store encode</a><a href="thumbnail.png">Thumbnail</a>
<h2>Feature loops</h2><section>
${Object.entries(demos).map(([id,title])=>`<article>
<video muted controls loop playsinline preload="metadata" aria-label="${title}">
<source src="clips/${id}.mp4" type="video/mp4"><source src="clips/${id}.webm" type="video/webm"></video>
<strong>${title}</strong><br>
<a href="clips/${id}.mp4">MP4</a><a href="clips/${id}.webm">WebM</a><a href="originals/${id}.mp4" download>Lossless original</a>
</article>`).join('')}
</section><h2>Store images</h2><section>
${images.map(id=>`<article><a href="posters/${id}"><img alt="${id.slice(3,-4)}" src="posters/${id}"></a>
<a href="store/${id}">App capture</a><a href="posters/${id}">Marketing image</a></article>`).join('')}
</section></html>`;
}
