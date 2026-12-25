
let frameCanvas,frameContext,overlay,fxFrame,fxTime=0,fxStamp=0,mouse=[.5,.5],fxMoving=false
const videoDeadline=new Deadline(),fxDeadline=new Deadline()
const videoMotion=['zoom','cinematic','parallax','depth']
let reducedMotion=false,slowMotion=false,slowSince=0,motionSignature=''
function checkMotion(snap,now){
 if(!settings.adaptive||paused||reducedMotion||capped||item.kind!=='Video'||!sourceFps||!item.effects.zoom)return
 const expected=Math.min(sourceFps*settings.speed,settings.fps)
 if(snap.fps==null||snap.elapsed<2500||snap.fps>=expected*.9){slowSince=0;return}
 if(!slowSince){slowSince=now;return}
 if(now-slowSince<2000)return
 // Avoid repeatedly toggling transforms on a clip that cannot sustain them.
 slowMotion=true;updateEffects(item.effects)
}
const quality=()=>({Low:.55,Medium:.75,High:1,Ultra:1,Custom:Math.min(1,Math.max(.25,settings.customQuality/100))}[settings.quality]||1)
function resetFrameCanvas(){
 if(frameCanvas){frameCanvas.width=frameCanvas.height=1;frameCanvas.remove()}
 frameCanvas=frameContext=null;videoDeadline.next=0
}
function videoFrame(v,t){
 if(!v.videoWidth||!videoDeadline.due(t,settings.fps))return
 if(!frameCanvas){
  frameCanvas=document.createElement('canvas')
  frameContext=frameCanvas.getContext('2d',{alpha:false,desynchronized:true})
  stage.prepend(frameCanvas)
 }
 const scale=Math.min(1,quality()*Math.min(innerWidth*devicePixelRatio/v.videoWidth,innerHeight*devicePixelRatio/v.videoHeight))
 const w=Math.max(1,Math.round(v.videoWidth*scale)),h=Math.max(1,Math.round(v.videoHeight*scale))
 if(frameCanvas.width!==w||frameCanvas.height!==h){frameCanvas.width=w;frameCanvas.height=h}
 if(frameCanvas.style.objectFit!==fit[settings.scale])frameCanvas.style.objectFit=fit[settings.scale]
 frameContext.drawImage(v,0,0,w,h);count(t)
}
async function animateImage(url,c){
 try{
  const data=await (await fetch(url)).arrayBuffer()
  const codec=new ImageDecoder({type:/\.gif(?:\?|$)/i.test(url)?'image/gif':'image/webp',data})
  await codec.tracks.ready
  const length=codec.tracks.selectedTrack.frameCount,ctx=c.getContext('2d')
  let index=0,handle=null,pending=false,closed=false,due=0
  async function tick(){
   handle=null
   if(closed||pending||(paused&&ready))return
   pending=true
   try{
    const {image}=await codec.decode({frameIndex:index})
    try{
     sourceWidth=image.displayWidth;sourceHeight=image.displayHeight
     const ratio=Math.min(1,innerWidth*devicePixelRatio/sourceWidth,innerHeight*devicePixelRatio/sourceHeight)*quality()
     const w=Math.max(1,Math.round(sourceWidth*ratio)),h=Math.max(1,Math.round(sourceHeight*ratio))
     if(c.width!==w)c.width=w
     if(c.height!==h)c.height=h
     ctx.clearRect(0,0,c.width,c.height);ctx.drawImage(image,0,0,w,h)
     const now=performance.now()
     const delay=Math.max(1000/settings.fps,(image.duration||100000)/1000/settings.speed)
     due=(due>now-delay?due:now)+delay
     ready=true;count(now);index=(index+1)%length
     if(length===1||(!index&&!settings.loop))animation.close()
     else if(!paused)handle=setTimeout(tick,Math.max(0,due-now))
    }finally{image.close()}
   }catch(e){if(!closed)error=e.message}
   finally{pending=false}
  }
  animation={
   update(){clearTimeout(handle);due=0;if(!paused&&!pending&&!closed)tick()},
   close(){if(!closed){closed=true;clearTimeout(handle);codec.close()}}
  }
  await tick()
 }catch(e){error='Animation decoder: '+e.message}
}
window.addEventListener('mousemove',e=>mouse=[e.clientX/innerWidth,e.clientY/innerHeight])
function opticalFilters(pct){
 let previous=document.getElementById('lens')
 previous?.remove()
 if(!pct('water')&&!pct('aberration'))return ''
 const svg=document.createElementNS('http://www.w3.org/2000/svg','svg')
 svg.id='lens';svg.setAttribute('width','0');svg.setAttribute('height','0')
 let filters=''
 if(pct('water'))filters+=`<feTurbulence type="fractalNoise" baseFrequency=".008 .052" numOctaves="1" result="waves"/><feDisplacementMap in="SourceGraphic" in2="waves" scale="${32*pct('water')}" xChannelSelector="R" yChannelSelector="G" result="ripple"/>`
 if(pct('aberration')){
  const source=pct('water')?'ripple':'SourceGraphic'
  filters+=['R','G','B'].map((channel,i)=>{
   let vector=[0,0,0];vector[i]=1
   return `<feColorMatrix in="${source}" values="${vector[0]} 0 0 0 0 0 ${vector[1]} 0 0 0 0 0 ${vector[2]} 0 0 0 0 0 1 0"/><feOffset dx="${(i-1)*pct('aberration')*9}" result="${channel}"/>`
  }).join('')+'<feBlend in="R" in2="G" mode="screen" result="rg"/><feBlend in="rg" in2="B" mode="screen"/>'
 }
 svg.innerHTML='<defs><filter id="optic" color-interpolation-filters="sRGB">'+filters+'</filter></defs>'
 document.body.append(svg)
 return 'url(#optic) '
}
function updateEffects(f){
 cancelAnimationFrame(fxFrame)
 fxMoving=false;fxDeadline.next=0;fxStamp=0
 const weight=k=>(settings.effectQuality?.[k]??100)/100
 const limit=settings.pressure||0
 const signature=[settings.adaptive,settings.fps,settings.speed,...videoMotion.map(k=>[f[k],weight(k)])].join('|')
 if(signature!==motionSignature){slowMotion=false;slowSince=0;motionSignature=signature}
 reducedMotion=item.kind==='Video'&&settings.adaptive&&(limit>=2||slowMotion)&&videoMotion.some(k=>f[k]&&weight(k))
 const costly=['water','blur','bloom','aberration','grain','rays','glow']
 const values=Object.create(null)
 for(const key of Object.keys(f)){
  const factor=reducedMotion&&videoMotion.includes(key)?0:costly.includes(key)?[1,.55,0][limit]:['snow','rain','particles'].includes(key)?[1,.6,.28][limit]:1
  values[key]=Number(f[key]||0)/100*weight(key)*factor
 }
 const pct=k=>values[k]||0
 if(!Object.keys(f).some(k=>pct(k))){
  overlay?.remove();overlay=null;stage.style.filter='';stage.style.transform=''
  document.getElementById('lens')?.remove();return
 }
 const filters=[opticalFilters(pct)]
 if(pct('blur'))filters.push('blur('+pct('blur')*12+'px)')
 if(pct('brightness'))filters.push('brightness('+(1+pct('brightness'))+')')
 if(pct('contrast'))filters.push('contrast('+(1+pct('contrast'))+')')
 if(pct('saturation'))filters.push('saturate('+(1+pct('saturation'))+')')
 if(pct('grayscale'))filters.push('grayscale('+pct('grayscale')+')')
 if(pct('grade'))filters.push('hue-rotate('+pct('grade')*180+'deg)')
 if(pct('glow'))filters.push('drop-shadow(0 0 '+pct('glow')*30+'px white)')
 stage.style.filter=filters.join(' ').trim()
 stage.style.transform=''
 const needsOverlay=['vignette','ambient','glow','fog','bloom','rays','snow','rain','particles','grain'].some(k=>pct(k))
 if(!needsOverlay&&overlay){overlay.width=1;overlay.remove();overlay=null}
 if(needsOverlay&&!overlay){overlay=document.createElement('canvas');document.body.append(overlay)}
 const w=Math.min(innerWidth*devicePixelRatio,Math.round(1440*quality())),h=Math.round(w*innerHeight/innerWidth)
 if(overlay&&overlay.width!==w)overlay.width=w
 if(overlay&&overlay.height!==h)overlay.height=h
 const g=overlay?.getContext('2d')
 const mot=['parallax','depth','zoom','cinematic','rain','snow','particles','fog','rays','grain','water'].some(k=>pct(k))
 fxMoving=mot||!!(pct('bloom')&&item.kind!=='Image')
 const transforms=['water',...videoMotion].some(k=>pct(k))
 const rainKinds=['snow','rain','particles','grain'].filter(k=>pct(k))
 function draw(t){
  if(!paused&&fxMoving)fxFrame=requestAnimationFrame(draw)
  if(t&&!fxDeadline.due(t,limit&&item.kind==='Video'?Math.min(settings.fps,30):settings.fps))return
  if(t){fxTime+=Math.min(100,t-fxStamp)*settings.speed/1000;fxStamp=t}
  const s=fxTime,a=Math.sin(s*.36),b=Math.cos(s*.48)
  if(pct('water'))document.querySelector('#lens feDisplacementMap')?.setAttribute('scale',String((28+18*Math.sin(s*2.2))*pct('water')))
  const z=1+.08*pct('parallax')+.08*pct('cinematic')+.08*pct('depth')+(.5+.5*a)*.18*pct('zoom')+.04*pct('water')
  if(transforms)stage.style.transform=`scale(${z}) translate(${(mouse[0]-.5)*6*pct('parallax')+a*3*pct('cinematic')}%,${(mouse[1]-.5)*6*pct('parallax')+b*3*pct('depth')}%) perspective(1200px) rotateY(${a*2*pct('depth')}deg) skewX(${Math.sin(s*2)*pct('water')}deg)`
  if(t&&mot&&item.kind==='Image')count(t)
  if(!g)return
  g.clearRect(0,0,w,h);g.globalAlpha=1
  function light(x,y,r,color,amount,edge=false){
   if(!amount)return
   let gradient=g.createRadialGradient(x,y,0,x,y,r)
   gradient.addColorStop(edge?1:0,color);gradient.addColorStop(edge?.35:1,'transparent')
   g.globalAlpha=amount;g.fillStyle=gradient;g.fillRect(0,0,w,h)
  }
  light(w*.5,h*.5,w*.58,'black',pct('vignette'),true)
  light(w*.76,h*.3,w*.8,'#ffba87',pct('ambient'))
  light(w*.42,h*.45,w*.55,'#ffeddf',pct('glow')*.6)
  light(w*(.5+a*.3),h*.94,w*.8,'white',pct('fog')*.7)
  if(pct('bloom')){
    let m=frameCanvas||media
    if(m && (m.width||m.readyState>1) && (m.complete!==false)){
     g.save();g.globalCompositeOperation='screen'
     if(pct('bloom')){g.filter='blur(14px) brightness(70%)';g.globalAlpha=pct('bloom');g.drawImage(m,0,0,w,h)}
     
     g.restore()
    }
  }
  g.fillStyle='white'
  if(pct('rays'))for(let i=0;i<14;i++){
   g.globalAlpha=pct('rays')*.055;g.beginPath();g.moveTo(w*.8,-50);g.lineTo(i*w/14+a*80,h);g.lineTo(i*w/14+42+b*70,h);g.fill()
  }
  for(const kind of rainKinds){
   const n=pct(kind)*(kind==='grain'?3000:260)
   g.globalAlpha=kind==='grain'?.14:.65
   for(let i=0;i<n;i++){
    let x=(i*71.61+Math.sin(i+s)*15+w)%w,y=(i*331.6+s*(kind==='rain'?510:kind==='snow'?48:-20)+h*10000)%h
    if(kind==='grain'){g.fillRect(Math.random()*w,Math.random()*h,1,1);continue}
    if(kind==='rain'){g.fillRect(x,y,1,12);continue}
    g.beginPath();g.arc(x,y,1+i%3,0,Math.PI*2);g.fill()
   }
  }
 }
 draw(0)
}
