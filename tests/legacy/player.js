'use strict'
const stage=document.querySelector('#stage')
let item,settings,paused,media,ready=false,error=null,fps=null
let total=0,sample=performance.now()
function count(){
 total++
 const now=performance.now()
 if(now-sample>=1000){fps=Math.round(total*10000/(now-sample))/10;sample=now;total=0}
}
function metrics(){return {ready,error,status:'Loading',time:media?.currentTime||0,fps:paused?0:fps}}
const fit={Fill:'cover',Fit:'contain',Stretch:'fill',Center:'scale-down','Original resolution':'none'}
const decoder={
 create(src){
  const v=document.createElement('video')
  v.playsInline=true;v.preload='auto';v.muted=true
  v.onloadeddata=()=>{videoFrame(v);ready=true}
  v.onerror=()=>error='Cannot decode this video in WebView2. Try H.264 MP4 or VP9 WebM. Code '+v.error?.code
  function frame(){videoFrame(v);v.requestVideoFrameCallback(frame)}
  v.requestVideoFrameCallback(frame)
  v.src=src
  return v
 },
 update(v){
  v.loop=settings.loop;v.volume=settings.volume/100;v.muted=settings.muted;v.playbackRate=settings.speed
  if(paused)v.pause();else v.play().catch(e=>{if(e.name!=='AbortError')error=e.message})
 }
}
function configure(c){
 item=c.item;settings=c.settings;paused=c.paused
 if(item.kind==='Model'||item.kind==='Project'){sceneConfig().catch(e=>error=e.message);return}
 if(!media){
  let src=item.url
  if(item.kind==='Animation'){media=document.createElement('canvas');animateImage(src,media)}
  else if(item.kind==='Video')media=decoder.create(src)
  else{
   media=new Image()
   media.onload=()=>{ready=true;updateEffects(item.effects)}
   media.onerror=()=>error='This image format cannot be decoded.'
   media.src=src
  }
  stage.append(media)
 }
 media.style.objectFit=fit[settings.scale]
 if(item.kind==='Video')decoder.update(media)
 updateEffects(item.effects)
}
