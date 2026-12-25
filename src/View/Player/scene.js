'use strict'
const Scene=(()=>{
 const tau=Math.PI*2
 const numeric=['x','y','scale','rotation','opacity','cameraX','cameraY','cameraZ']
 function ease(t,k){
  if(k==='Ease-in')return t*t
  if(k==='Ease-out')return t*(2-t)
  if(k==='Ease-in-out')return t*t*(3-2*t)
  if(k==='Cubic')return t**3
  if(k==='Elastic')return t===0||t===1?t:1-2**(-10*t)*Math.cos(t*21)
  if(k==='Bounce'){
   if(t<1/2.75)return 7.5625*t*t
   if(t<2/2.75)return 7.5625*(t-=1.5/2.75)*t+.75
   if(t<2.5/2.75)return 7.5625*(t-=2.25/2.75)*t+.9375
   return 7.5625*(t-=2.625/2.75)*t+.984375
  }
  return t
 }
 function sample(layer,time){
  const keys=layer.keys
  if(!keys?.length)return layer
  let b=keys.findIndex(k=>k.time>time)
  if(b<=0)return {...layer,...(b<0?keys.at(-1):keys[0])}
  const a=keys[b-1],z=keys[b],t=ease((time-a.time)/(z.time-a.time),a.ease)
  let result={...layer}
  for(const k of numeric)result[k]=a[k]+(z[k]-a[k])*t
  result.color='#'+[1,3,5].map(i=>{
   const u=parseInt(a.color.slice(i,i+2),16),v=parseInt(z.color.slice(i,i+2),16)
   return Math.max(0,Math.min(255,Math.round(u+(v-u)*t))).toString(16).padStart(2,'0')
  }).join('')
  return result
 }
 function layer(kind,name,asset){
  return {kind,name:name||kind,asset,x:50,y:50,scale:1,rotation:0,opacity:1,color:'#cebaff',visible:true,locked:false,
   cameraX:0,cameraY:0,cameraZ:3.6,light:3,sky:'#ddeeff',spin:.4,shadows:true,
   keys:[],text:'LumaDesk',size:kind==='Text'?85:4,shape:'Circle',count:130,speed:45,gravity:2,direction:-90,lifetime:8,rate:18,sync:false,band:'Bass',style:'Spectrum'}
 }
 function key(l,time,ease){
  return Object.fromEntries([['time',time],['ease',ease],['color',l.color],...numeric.map(k=>[k,l[k]])])
 }
 function project(){return {version:'1.0',projectName:'New scene',width:3840,height:2160,duration:12,fps:60,speed:1,loop:true,background:'#121529',layers:[]}}
 class Stage{
  constructor(canvas,p,url,onError){
   this.canvas=canvas;this.p=p;this.ctx=canvas.getContext('2d');this.cache=new Map();this.url=url;this.fail=onError;this.stopped=false
  }
  async load(l){
   if(!l.asset)return
   const src=this.url(l.asset)
   if(!src.startsWith('https://media.invalid/'))throw new Error('Unavailable local asset')
   if(this.cache.has(src))return
   this.cache.set(src,null)
   if(l.kind==='Model'){
    if(!window.loadModel){
     window.modelImport??=new Promise((resolve,reject)=>{
      const script=document.createElement('script')
      script.src=location.hostname==='ui.invalid'?'Player/models.js':'models.js'
      script.onload=resolve;script.onerror=()=>reject(new Error('3D engine unavailable'));document.head.append(script)
     })
     await window.modelImport
    }
    const model=await window.loadModel(src)
    if(this.stopped)model.dispose();else this.cache.set(src,model)
    return
   }
   const m=l.kind==='Image'?new Image():document.createElement(l.kind==='Audio'?'audio':'video')
   m.crossOrigin='anonymous'
   m.loop=true;m.muted=l.kind!=='Audio'
   const loaded=new Promise((resolve,reject)=>{
    m[l.kind==='Image'?'onload':'onloadeddata']=resolve
    m.onerror=()=>reject(new Error('Cannot load '+l.name))
   })
   m.src=src
   if(l.kind==='Audio'){
    this.audio??=new AudioContext()
    const source=this.audio.createMediaElementSource(m)
    const analyser=this.audio.createAnalyser();analyser.fftSize=512
    source.connect(analyser);analyser.connect(this.audio.destination)
    m.spectrum=analyser
   }
   await loaded
   if(this.stopped){m.pause?.();return}
   this.cache.set(src,m)
  }
  async prepare(){await Promise.all(this.p.layers.filter(l=>l.visible).map(l=>this.load(l)))}
  dispose(){
   this.stopped=true
   for(let m of this.cache.values()){m?.dispose?.();if(m?.pause){m.pause();m.removeAttribute('src');m.load()}}
   this.cache.clear();this.audio?.close()
  }
  paint(t,playing,speed=1,volume=0,override=null){
   const p=this.p,g=this.ctx
   g.setTransform(this.canvas.width/p.width,0,0,this.canvas.height/p.height,0,0)
   g.fillStyle=p.background;g.fillRect(0,0,p.width,p.height)
   let bands={Bass:0,Mid:0,High:0}
   for(const l of p.layers){
    const m=l.asset&&this.cache.get(this.url(l.asset))
    if(!m?.pause)continue
    if(!l.visible){if(!m.paused)m.pause();continue}
    if(!playing){if(!m.paused)m.pause()}
    else if(m.paused){this.audio?.resume();m.play().catch(e=>this.fail(e.message))}
    if(Math.abs(m.currentTime-t%m.duration)>.2)m.currentTime=t%m.duration
    m.playbackRate=Math.min(8,Math.max(.1,speed));m.volume=volume
    if(m.spectrum&&l.visible){
     const bins=m.bins??=new Uint8Array(256)
     m.spectrum.getByteFrequencyData(bins)
     const avg=(a,b)=>{let sum=0;for(let i=a;i<b;i++)sum+=bins[i];return sum/((b-a)*255)}
     bands={Bass:avg(0,5),Mid:avg(5,40),High:avg(40,170)}
    }
   }
   for(let base of p.layers){
    if(!base.visible)continue
    const l=base===override?base:sample(base,t),m=l.asset&&this.cache.get(this.url(l.asset))
    g.save()
    g.translate(l.x*p.width/100,l.y*p.height/100);g.rotate(l.rotation*tau/360);g.scale(l.scale,l.scale)
    g.globalAlpha=Math.min(1,Math.max(0,l.opacity))
    const beat=l.sync?bands[l.band]||0:0
    g.fillStyle=g.strokeStyle=beat?`hsl(${250+beat*140} 90% 70%)`:l.color
    if(l.kind==='Text'){
     g.font='600 '+l.size+'px Segoe UI';g.textAlign='center';g.textBaseline='middle';g.fillText(l.text,0,0)
    }else if(l.kind==='Shape'){
     if(l.shape==='Circle'){g.beginPath();g.arc(0,0,150,0,tau);g.fill()}
     else g.fillRect(-210,-120,420,240)
    }else if(l.kind==='Particles'){
     const angle=l.direction*tau/360,life=Math.max(.1,l.lifetime)
     for(let i=0;i<Math.min(2500,l.count,l.rate*life)*((this.limits?.effectQuality?.particles??100)/100)*[1,.6,.28][this.limits?.pressure||0];i++){
      const age=(t+i/Math.max(l.rate,1))%life
      let x=(i*1723.8%p.width)-p.width/2+age*Math.cos(angle)*l.speed
      let y=(i*811.9%p.height)-p.height/2+age*Math.sin(angle)*l.speed+l.gravity*age*age*.5
      g.globalAlpha=Math.max(0,Math.min(1,l.opacity*Math.sin(Math.PI*age/life)))
      g.beginPath();g.arc(x,y,l.size*(.3+(i%11)/11)*(1+beat*2),0,tau);g.fill()
     }
    }else if(l.kind==='Audio'&&m){
     const arr=m.graph??=new Uint8Array(256),wave=l.style==='Waveform'
     if(wave)m.spectrum.getByteTimeDomainData(arr);else m.spectrum.getByteFrequencyData(arr)
     const step=Math.ceil(100/Math.max(1,this.limits?.effectQuality?.visualizer??100))*(1+(this.limits?.pressure||0))
     if(this.limits?.effectQuality?.visualizer!==0)for(let i=0;i<128;i+=step)g.fillRect((i-64)*10,0,7*step,wave?arr[i]-128:-arr[i])
    }else if(m){
     let image=l.kind==='Model'?m.draw(t,l):m
     const w=image.videoWidth||image.naturalWidth||image.width,h=image.videoHeight||image.naturalHeight||image.height
     const ratio=l.kind==='Model'?p.height/w:Math.max(p.width/w,p.height/h)
     if(w&&h)g.drawImage(image,-w*ratio/2,-h*ratio/2,w*ratio,h*ratio)
    }
    g.restore()
   }
  }
 }
 return {Stage,project,layer,key,sample,ease}
})()
if(typeof module!=='undefined')module.exports=Scene
