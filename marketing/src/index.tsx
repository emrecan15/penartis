import React from 'react';
import {AbsoluteFill, Composition, Img, registerRoot, staticFile, useCurrentFrame, useVideoConfig} from 'remotion';
import '@fontsource-variable/manrope';
import '@fontsource/instrument-serif/latin-400-italic.css';
import takes from './takes.json';

const ink='#17181c', paper='#f5f3ed', amber='#F2B66D', copper='#9a551e';
const font='Manrope Variable', serif='Instrument Serif';
const clamp=(x:number)=>Math.max(0,Math.min(1,x));
const smooth=(x:number)=>clamp(x)**2*(3-2*clamp(x));
const ramp=(t:number,start:number,end:number)=>smooth((t-start)/(end-start));
const out=(x:number)=>1-(1-clamp(x))**4;
const center:React.CSSProperties={display:'flex',alignItems:'center',justifyContent:'center'};
const logo=(size:number)=><Img src={staticFile('mark.png')} style={{width:size,height:size,objectFit:'contain'}}/>;

type Key=[number,number,number,number];
type Chapter={take:keyof typeof takes; title:string; emphasis:string; tags:[number,string][]; keys:Key[]; cuts?:number[]};
const chapters:Chapter[]=[
  {take:'draw',title:'Draw on',emphasis:'any screen.',tags:[[0,'Freehand'],[128,'Highlighter'],[220,'Annotations']],
    keys:[[0,1,960,540],[93,1.62,570,527],[182,1.62,585,580],[290,1,960,540],[397,1,960,540],[460,1,960,540]]},
  {take:'shapes',title:'Turn ideas into',emphasis:'precision.',tags:[[0,'Draw and hold'],[322,'Lasso and move']],
    keys:[[0,1,960,540],[66,2.13,482,579],[93,2.13,482,579],[158,2.13,960,579],[190,2.13,960,579],[254,2.13,1484,579],[277,2.13,1484,579],[340,1,960,540],[480,1,960,540]]},
  {take:'present',title:'Present with',emphasis:'confidence.',tags:[[0,'Spotlight'],[210,'Laser pointer'],[336,'Fading ink']],
    keys:[[0,1.79,527,788],[50,1.68,554,761],[163,1,960,540],[293,1,960,540],[375,2.16,1480,547],[405,2.16,1480,547],[461,1,960,540]]},
  {take:'boards',title:'A workspace',emphasis:'without limits.',tags:[[0,'Whiteboard'],[240,'Blackboard']],cuts:[240],
    keys:[[0,1,960,540],[97,1.16,995,554],[206,1,960,540],[239,1,960,540],[240,1.01,960,540],[333,1.16,986,504],[441,1,960,540]]},
  {take:'style',title:'Make it',emphasis:'yours.',tags:[[0,'Pen controls'],[70,'Light and dark'],[178,'Custom accents'],[366,'Pen and tablet']],cuts:[70,366],
    keys:[[0,1.73,530,775],[69,1.8,521,781],[70,1,960,540],[158,1.04,960,530],[227,1.64,960,502],[310,1.64,960,502],[361,1.04,960,530],[365,1.04,960,530],[366,1.48,960,460],[453,1.02,960,535]]},
];

function camera(keys:Key[],f:number){
  let [a,z,x,y]=keys[0];
  for(const [b,k,u,v] of keys.slice(1)){
    if(f<=b){
      const t=ramp(f,a,b);z+=(k-z)*t;x+=(u-x)*t;y+=(v-y)*t;
      break;
    }
    [a,z,x,y]=[b,k,u,v];
  }
  const axis=(size:number,c:number)=>Math.max(size*(1-z),Math.min(0,size/2-c*z));
  return 'translate('+axis(1920,x)+'px,'+axis(1080,y)+'px) scale('+z+')';
}
const Word=({text,color}:{text:string;color:string})=>
 <span style={{fontFamily:serif,fontWeight:400,fontStyle:'italic',fontSize:'1.22em',color,letterSpacing:'-.026em'}}>{text}</span>;

function Rule({progress,width}:{progress:number;width:number}){
  return <svg viewBox="0 0 480 42" style={{width,overflow:'visible'}}>
    <path d="M4 30 Q179 -3 474 12 Q422 12 293 29" fill="none" stroke={amber} strokeWidth="6" strokeLinecap="round" strokeLinejoin="round"
      pathLength={1} strokeDasharray="1" strokeDashoffset={1-progress}/>
  </svg>;
}
function Bookend({t,end=false}:{t:number;end?:boolean}){
  const first=out(t/61),next=out((t-24)/56);
  const exit=end?0:ramp(t,202,240);
  return <AbsoluteFill style={{...center,background:ink,fontFamily:font,color:paper}}>
    <div style={{...center,flexDirection:'column',opacity:1-exit,transform:'translateY('+(-exit*62)+'px) scale('+(1+.032*t/240)+')'}}>
      <div style={{...center,opacity:first,transform:'translateY('+(1-first)*42+'px) scale('+(.82+.18*first)+')'}}>
        {logo(end?188:152)}
        {!end&&<span style={{fontSize:80,fontWeight:700,letterSpacing:-4,marginLeft:24}}>Penartis</span>}
      </div>
      {end&&<div style={{fontSize:69,fontWeight:650,letterSpacing:-3,marginTop:27,opacity:next}}>Penartis – Screen Pen</div>}
      <div style={{fontSize:end?94:124,fontWeight:520,letterSpacing:'-.061em',lineHeight:1.27,marginTop:end?12:37,opacity:next,transform:'translateY('+(1-next)*50+'px)'}}>
        {end?'Draw. Highlight. ':'Your screen. '}
        <span style={{position:'relative',marginLeft:13,opacity:out((t-46)/54)}}><Word text={end?'Present.':'Your canvas.'} color={amber}/>
          <div style={{position:'absolute',bottom:-47,left:0,width:'100%',lineHeight:0}}><Rule width={end?263:477} progress={ramp(t,75,132)}/></div>
        </span>
      </div>
    </div>
  </AbsoluteFill>
}

const cards:[number,string,string,string][]=[
  [0,'Draw on','any screen.','Freehand   /   Highlighter   /   Arrows'],
  [1,'Hold to','shape.','Circle   /   Triangle   /   Rectangle'],
  [1,'Select and','move.','Lasso   /   Move   /   Resize'],
  [2,'Guide the','room.','Spotlight'],
  [3,'Map the','process.','Whiteboard'],
  [3,'Explain in','motion.','Blackboard'],
  [4,'Make it','yours.','Custom accent colors'],
  [4,'Fine-tune your','pen.','Pressure curve   /   Test pad'],
];
function Feature({index,f,card}:{index:number;f:number;card?:number}){
  const still=card===undefined?undefined:takes.store[card];
  const chapter=chapters[index],dark=index%2===0;
  const [,title,emphasis]=card===undefined?[0,chapter.title,chapter.emphasis]:cards[card];
  const color=dark?paper:ink, accent=dark?amber:copper;
  const appear=still?1:out((f+1)/43), exit=still?0:ramp(f,450,481);
  const fade=still?1:ramp(f,-1,21)*(1-exit);
  const text=still?1:out((f+1)/54);
  const tags:Chapter['tags']=card===undefined?chapter.tags:[[0,cards[card][3]]];
  const active=tags.filter(([key])=>key<=f).length-1;
  const moving=chapter.cuts?.reduce((n,c)=>n+1-smooth(Math.abs(f-c)/10),0)??0;
  const src=still??takes[chapter.take][f];
  const zoom=still?'none':camera(chapter.keys,f);
  const bridge=still?0:(index>0?1-ramp(f,0,20):0)+(index<4?exit:0);
  const tone=dark?bridge*.5:1-bridge*.5;
  const background='rgb('+[23+222*tone,24+219*tone,28+209*tone].join(',')+')';
  return <AbsoluteFill style={{fontFamily:font,background,color}}>
    <AbsoluteFill style={{opacity:fade}}>
      <div style={{position:'absolute',left:95,top:67,...center,gap:13,fontSize:34,fontWeight:720,letterSpacing:-1.45}}>
        {logo(56)}Penartis
      </div>
      <div style={{position:'absolute',right:98,top:79,fontSize:25,letterSpacing:3,fontWeight:650}}>
        <span style={{color:accent}}>0{(card??index)+1}</span><span style={{opacity:.48}}>　/　0{still?8:5}</span>
      </div>
      <div style={{textAlign:'center',position:'absolute',width:'100%',top:38,fontSize:70,fontWeight:550,letterSpacing:'-.056em',
        transform:'translateY('+(1-text)*35+'px)'}}>
        {title} <span style={{marginLeft:10}}><Word text={emphasis} color={accent}/></span>
      </div>
      <div style={{position:'absolute',left:228,top:171,width:1464,height:823.5,transformOrigin:'50% 58%',
        transform:'perspective(3200px) translateY('+((1-appear)*86-exit*29)+'px) rotateX('+((1-appear)*6)+'deg) scale('+(.936+appear*.064-exit*.04)+')'}}>
        <div style={{position:'absolute',inset:-11,borderRadius:32,background:'#111215',border:'2px solid #545457',boxShadow:'0 18px 40px #0002'}}/>
        <div style={{position:'absolute',inset:0,overflow:'hidden',borderRadius:22,background:ink}}>
          <div style={{transformOrigin:'top left',transform:'scale(.7625)',width:1920,height:1080,opacity:still?1:1-moving*.89}}>
            <Img src={staticFile(src)} style={{display:'block',width:1920,height:1080,transformOrigin:'top left',transform:zoom}}/>
          </div>
        </div>
      </div>
      <div style={{position:'absolute',bottom:20,width:'100%',...center,gap:32}}>
        {tags.map(([,label],k)=><div key={label} style={{...center,gap:12,opacity:still||k===active?1:.53,fontWeight:600,fontSize:21,letterSpacing:'.02em'}}>
          <div style={{width:9,height:9,borderRadius:'50%',background:still||k===active?accent:color}}/>{label}
        </div>)}
      </div>
    </AbsoluteFill>
    {!still&&<div style={{position:'absolute',bottom:0,height:4,background:amber,width:(f/480*100)+'%',opacity:fade}}/>}
  </AbsoluteFill>;
}

function Film(){
  const f=useCurrentFrame()*(60/useVideoConfig().fps);
  if(f<240)return <Bookend t={f}/>;
  if(f>=2640)return <Bookend t={f-2640} end/>;
  return <Feature index={Math.floor((f-240)/480)} f={(f-240)%480}/>;
}

function Poster(){
  const n=useCurrentFrame();
  if(n>0)return <Feature index={cards[n-1][0]} f={432} card={n-1}/>;
  return <AbsoluteFill style={{background:ink,color:paper,fontFamily:font}}>
    <div style={{position:'absolute',left:108,top:139,...center,fontSize:59,gap:20,fontWeight:720,letterSpacing:-3}}>{logo(103)}Penartis</div>
    <div style={{position:'absolute',top:365,left:112,fontSize:123,fontWeight:550,lineHeight:1.12,letterSpacing:'-.064em'}}>Your screen.<br/>
      <Word text="Your canvas." color={amber}/><div style={{lineHeight:0,marginTop:7}}><Rule width={508} progress={1}/></div>
    </div>
    <div style={{position:'absolute',left:118,top:838,fontSize:34,fontWeight:520,letterSpacing:-1}}>Draw. Highlight. Present.</div>
    <div style={{position:'absolute',left:852,top:174,transform:'perspective(3000px) rotateY(-13deg) rotateZ(-4deg)',transformOrigin:'center left'}}>
      <Img src={staticFile(takes.store[0])} style={{width:1360,borderRadius:32,border:'12px solid #08090c',outline:'2px solid #68676b',boxShadow:'0 28px 70px #0005'}}/>
    </div>
  </AbsoluteFill>;
}

const Root=()=> <>
  <Composition id="Master" component={Film} durationInFrames={2880} width={1920} height={1080} fps={60}/>
  <Composition id="Preview" component={Film} durationInFrames={960} width={1920} height={1080} fps={20}/>
  <Composition id="Posters" component={Poster} durationInFrames={9} width={1920} height={1080} fps={60}/>
</>;
registerRoot(Root);
