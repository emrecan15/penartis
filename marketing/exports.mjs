import {spawn} from 'node:child_process';
import {readFileSync, mkdirSync} from 'node:fs';
import {once} from 'node:events';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const base='../artifacts/marketing';
const ffmpeg='node_modules/@ffmpeg-installer/win32-x64/ffmpeg.exe';
for (const dir of ['originals','clips']) mkdirSync(base+'/'+dir,{recursive:true});
const names=['draw','shapes','present','boards','style'];
for(const name of process.argv.length>2?process.argv.slice(2):names){
  const frames=JSON.parse(readFileSync('public/'+name+'.json'));
  if(frames.length!==480)throw Error('Incomplete capture '+name);
  const out=base+'/originals/'+name+'.mp4';
  const clip=base+'/clips/'+name;
  console.log('Encoding '+name);
  const encode=(options)=>spawn(ffmpeg,['-hide_banner','-loglevel','error','-y',...options],{stdio:['pipe','inherit','inherit']});
  const raw=encode(['-f','image2pipe','-framerate','60','-vcodec','png','-i','pipe:0','-an','-c:v','libx264rgb','-crf','0','-threads','6','-preset','veryfast',out]);
  const finished=once(raw,'exit');
  for(const path of frames)if(!raw.stdin.write(readFileSync('public/'+path)))await once(raw.stdin,'drain');
  raw.stdin.end();
  if((await finished)[0])throw Error('Source encode failed');
  const filter='fps=30,scale=1440:810:flags=lanczos,format=yuv420p,fade=in:0:9,fade=out:230:9';
  const web=encode(['-i',out,'-filter_complex',filter+',split[m][w]',
    '-map','[m]','-c:v','libx264','-preset','fast','-threads','5','-crf','17','-movflags','+faststart',clip+'.mp4',
    '-map','[w]','-c:v','libvpx-vp9','-row-mt','1','-threads','6','-tile-columns','2','-speed','4','-crf','26','-b:v','0',clip+'.webm']);
  if((await once(web,'exit'))[0])throw Error('Web encode failed');
}
