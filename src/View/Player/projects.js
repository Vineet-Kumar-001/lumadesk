let sceneRenderer,sceneClock=0,sceneTick,sceneLast=0,scenePending=false
const sceneDeadline=new Deadline()
async function sceneConfig(){
 if(!sceneRenderer){
  const p=item.project||Scene.project()
  if(item.kind==='Model')p.layers=[Scene.layer('Model',item.name,item.id+'/'+encodeURIComponent(item.entry))]
  media=document.createElement('canvas')
  stage.append(media)
  sceneRenderer=new Scene.Stage(media,p,path=>'https://media.invalid/'+path,e=>error=e)
  scenePending=true
  try{await sceneRenderer.prepare()}catch(e){error=e.message;return}
  scenePending=false
 }
 if(scenePending)return
 sceneDeadline.next=0;sceneLast=0
 cancelAnimationFrame(sceneTick)
 const p=sceneRenderer.p
 const ratio=Math.min(1,innerWidth*devicePixelRatio/p.width,innerHeight*devicePixelRatio/p.height)*quality()
 const w=Math.max(1,Math.round(p.width*ratio)),h=Math.max(1,Math.round(p.height*ratio))
 if(media.width!==w)media.width=w
 if(media.height!==h)media.height=h
 sourceWidth=p.width;sourceHeight=p.height
 sceneRenderer.limits=settings
 media.style.objectFit=fit[settings.scale]
 function frame(now){
  if(!paused)sceneTick=requestAnimationFrame(frame)
  if(now&&!sceneDeadline.due(now,Math.min(p.fps,settings.fps)))return
  if(now){sceneClock+=Math.min(100,now-sceneLast)*p.speed*settings.speed/1000;sceneLast=now}
  if(sceneClock>p.duration){
   if(p.loop)sceneClock%=p.duration
   else{sceneClock=p.duration;cancelAnimationFrame(sceneTick)}
  }
  sceneRenderer.paint(sceneClock,!paused&&sceneClock<p.duration,p.speed*settings.speed,settings.muted?0:settings.volume/100)
  ready=true;if(now)count(now)
 }
 frame(0)
 updateEffects(item.effects)
}
