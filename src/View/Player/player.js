
'use strict'
const stage=document.querySelector('#stage'),meter=new FrameMeter()
let item,settings,paused=false,media,ready=false,error=null,sourceFps=null
let animation=null,videoHandle=null,lastVideo=null,rateSamples=[],capped=false,actualPath=''
let sourceWidth=0,sourceHeight=0
function count(t=performance.now()){meter.mark(t)}
function metrics(){
 const video=item?.kind==='Video'
 const qualityInfo=video?media.getVideoPlaybackQuality():null
 const now=performance.now(),snap=meter.snapshot(now)
 if(video)checkMotion(snap,now)
 return {...snap,ready,error,status:'Loading',time:media?.currentTime??null,
  fps:paused?0:snap.fps??null,backend:actualPath+(reducedMotion?' · motion effects off':''),sourceFps,
  dropped:qualityInfo?.droppedVideoFrames??null,totalVideoFrames:qualityInfo?.totalVideoFrames??null,
  sourceWidth,sourceHeight,canvasWidth:frameCanvas?.width||media?.width||null,
  canvasHeight:frameCanvas?.height||media?.height||null,staticFrame:item?.kind==='Image'&&!fxMoving}
}
const fit={Fill:'cover',Fit:'contain',Stretch:'fill',Center:'scale-down','Original resolution':'none'}
function selectPath(v){
 const useCanvas=(sourceFps??60)*settings.speed>settings.fps+0.75 || settings.quality==='Low' || settings.quality==='Custom'
 if(useCanvas!==capped){meter.clear();lastVideo=null;resetFrameCanvas();capped=useCanvas}
 v.style.visibility=useCanvas?'hidden':'visible'
 actualPath=useCanvas?'Video · paced canvas':'Video · direct compositor'
 if(useCanvas&&v.readyState>=2&&!frameCanvas)videoFrame(v,performance.now())
}
function submitted(now,meta){
 videoHandle=null
 if(paused||media.ended)return
 const delta=lastVideo?meta.presentedFrames-lastVideo.presentedFrames:1
 if(lastVideo&&delta>0&&meta.mediaTime>lastVideo.mediaTime&&rateSamples.length<45){
  const gap=(meta.mediaTime-lastVideo.mediaTime)/delta
  if(gap>0&&gap<1)rateSamples.push(gap)
  if(rateSamples.length===12||rateSamples.length===45){
   sourceFps=estimateRate(rateSamples)
   selectPath(media)
  }
 }
 lastVideo=meta
 if(capped)videoFrame(media,meta.expectedDisplayTime)
 else meter.mark(meta.presentationTime,Math.max(1,delta))
 videoHandle=media.requestVideoFrameCallback(submitted)
}
const decoder={
 create(src){
  const v=document.createElement('video')
  v.playsInline=true;v.preload='auto';v.muted=true
  v.onloadeddata=()=>{
    sourceWidth=v.videoWidth;sourceHeight=v.videoHeight
    selectPath(v);ready=true;if(item.effects.bloom)updateEffects(item.effects)
  }
  v.onerror=()=>error='Cannot decode video. Try H.264 MP4 or VP9 WebM. Code '+v.error?.code
  v.src=src
  return v
 },
 update(v){
  v.loop=settings.loop;v.volume=settings.volume/100;v.muted=settings.muted
  if(v.playbackRate!==settings.speed)v.playbackRate=settings.speed
  selectPath(v)
  if(paused){
   v.pause()
   if(videoHandle!==null)v.cancelVideoFrameCallback(videoHandle)
   videoHandle=lastVideo=null
  }else{
   if(videoHandle===null)videoHandle=v.requestVideoFrameCallback(submitted)
   if(v.paused&&!v.ended)v.play().catch(e=>{if(e.name!=='AbortError')error=e.message})
  }
 }
}
function configure(c){
 const reset=paused!==c.paused||settings?.fps!==c.settings.fps||settings?.speed!==c.settings.speed
 item=c.item;settings=c.settings;paused=c.paused
 if(reset){meter.clear();lastVideo=null;videoDeadline.next=0}
 if(item.kind==='Model'||item.kind==='Project'){
  actualPath='Studio · Canvas 2D'
  sceneConfig().catch(e=>error=e.message);return
 }
 if(!media){
  if(item.kind==='Animation'){
   actualPath='ImageDecoder · canvas'
   media=document.createElement('canvas');animateImage(item.url,media)
  }else if(item.kind==='Video')media=decoder.create(item.url)
  else{
   actualPath='Image · retained layer'
   media=new Image();media.decoding='async'
   media.onload=()=>{sourceWidth=media.naturalWidth;sourceHeight=media.naturalHeight;ready=true;updateEffects(item.effects)}
   media.onerror=()=>error='This image format cannot be decoded.'
   media.src=item.url
  }
  stage.append(media)
 }
 media.style.objectFit=fit[settings.scale]
 if(item.kind==='Video')decoder.update(media)
 if(animation)animation.update()
 if(item.kind!=='Image'||ready)updateEffects(item.effects)
}
window.addEventListener('pagehide',()=>{
 animation?.close()
 if(media?.pause){media.pause();media.removeAttribute('src');media.load()}
 sceneRenderer?.dispose()
 resetFrameCanvas()
})
