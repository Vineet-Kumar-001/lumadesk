let frameCanvas,lastDraw=-Infinity,overlay,fxFrame,fxTime=0,fxStamp=0,mouse=[.5,.5]
const quality=()=>({Low:.45,Medium:.65,High:.85,Ultra:1,Custom:settings.customQuality/100}[settings.quality]||1)
function videoFrame(v){
 const t=performance.now(),interval=1000/settings.fps
 if((paused&&frameCanvas)||t-lastDraw<interval-2)return
 lastDraw=Number.isFinite(lastDraw)?t-Math.max(0,Math.min(interval/2,(t-lastDraw-interval))):t
 if(!frameCanvas){
  frameCanvas=document.createElement('canvas')
  v.style.visibility='hidden'
  stage.prepend(frameCanvas)
 }
 const scale=Math.min(1,quality()*Math.max(innerWidth*devicePixelRatio/v.videoWidth,innerHeight*devicePixelRatio/v.videoHeight))
 const width=Math.max(1,Math.round(v.videoWidth*scale))
 if(frameCanvas.width!==width||!frameCanvas.dataset.sized){
  frameCanvas.width=width;frameCanvas.height=Math.round(v.videoHeight*scale);frameCanvas.dataset.sized=1
 }
 frameCanvas.style.objectFit=fit[settings.scale]
 frameCanvas.getContext('2d',{alpha:false}).drawImage(v,0,0,frameCanvas.width,frameCanvas.height)
 count()
}
async function animateImage(url,c){
 try{
  const bytes=await (await fetch(url)).arrayBuffer()
  const decoder=new ImageDecoder({type:/\.gif(?:\?|$)/i.test(url)?'image/gif':'image/webp',data:bytes})
  await decoder.tracks.ready
  const length=decoder.tracks.selectedTrack.frameCount
  let index=0
  async function tick(){
   if(paused&&ready){setTimeout(tick,250);return}
   const {image}=await decoder.decode({frameIndex:index})
   if(!ready){c.width=image.displayWidth;c.height=image.displayHeight}
   const ctx=c.getContext('2d');ctx.clearRect(0,0,c.width,c.height);ctx.drawImage(image,0,0)
   const delay=Math.max(1000/settings.fps,(image.duration||100000)/1000/settings.speed)
   image.close();ready=true;count()
   if(length>1){index=(index+1)%length;if(index||settings.loop)setTimeout(()=>tick().catch(e=>error=e.message),delay)}
   else decoder.close()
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
 const pct=k=>Number(f[k]||0)/100
 stage.style.filter=opticalFilters(pct)+`blur(${pct('blur')*12}px) brightness(${1+pct('brightness')}) contrast(${1+pct('contrast')}) saturate(${1+pct('saturation')}) grayscale(${pct('grayscale')}) hue-rotate(${pct('grade')*180}deg) drop-shadow(0 0 ${pct('glow')*30}px white)`
 stage.style.transform=''
 overlay?.remove()
 if(!Object.values(f).some(v=>Number(v)))return
 overlay=document.createElement('canvas')
 document.body.append(overlay)
 const w=overlay.width=Math.round(1280*quality()),h=overlay.height=Math.round(w*innerHeight/innerWidth)
 const g=overlay.getContext('2d')
 const mot=['parallax','depth','zoom','cinematic','rain','snow','particles','fog','rays','grain','water'].some(k=>pct(k))
 function draw(t){
  if(!paused&&mot)fxFrame=requestAnimationFrame(draw)
  if(t&&t-fxStamp<1000/settings.fps-1)return
  if(t){fxTime+=Math.min(100,t-fxStamp)*settings.speed/1000;fxStamp=t}
  const s=fxTime,a=Math.sin(s*.36),b=Math.cos(s*.48)
  if(pct('water'))document.querySelector('#lens feDisplacementMap')?.setAttribute('scale',String((28+18*Math.sin(s*2.2))*pct('water')))
  const z=1+.08*pct('parallax')+.08*pct('cinematic')+.08*pct('depth')+(.5+.5*a)*.18*pct('zoom')+.04*pct('water')
  stage.style.transform=`scale(${z}) translate(${(mouse[0]-.5)*6*pct('parallax')+a*3*pct('cinematic')}%,${(mouse[1]-.5)*6*pct('parallax')+b*3*pct('depth')}%) perspective(1200px) rotateY(${a*2*pct('depth')}deg) skewX(${Math.sin(s*2)*pct('water')}deg)`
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
    if(m && (m.width||m.readyState>1)){
     g.save();g.globalCompositeOperation='screen'
     if(pct('bloom')){g.filter='blur(14px) brightness(70%)';g.globalAlpha=pct('bloom');g.drawImage(m,0,0,w,h)}
     
     g.restore()
    }
  }
  g.fillStyle='white'
  if(pct('rays'))for(let i=0;i<14;i++){
   g.globalAlpha=pct('rays')*.055;g.beginPath();g.moveTo(w*.8,-50);g.lineTo(i*w/14+a*80,h);g.lineTo(i*w/14+42+b*70,h);g.fill()
  }
  for(const kind of ['snow','rain','particles','grain']){
   const n=pct(kind)*(kind==='grain'?3000:260)
   g.globalAlpha=kind==='grain'?.14:.65
   for(let i=0;i<n;i++){
    let x=(i*71.61+Math.sin(i+s)*15+w)%w,y=(i*331.6+s*(kind==='rain'?510:kind==='snow'?48:-20)+h*10000)%h
    if(kind==='grain'){g.fillRect(Math.random()*w,Math.random()*h,1,1);continue}
    if(kind==='rain'){g.fillRect(x,y,1,12);continue}
    g.beginPath();g.arc(x,y,1+i%3,0,Math.PI*2);g.fill()
   }
  }
  if(mot&&item.kind==='Image')count()
 }
 draw(0)
}
