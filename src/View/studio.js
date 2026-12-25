nav.splice(nav.indexOf('Monitor Manager'),0,'Wallpaper Studio')
let project=Scene.project(),projectId=null,layerIndex=-1,clock=0,playing=false,stageView=null,loopId,previous=0,undo=[],redo=[],loadedDraft=false,editingKey=false
const studioPage='Wallpaper Studio'
const currentLayer=()=>project.layers[layerIndex]
const clone=v=>structuredClone(v)
function snapshot(){undo.push(clone(project));if(undo.length>50)undo.shift();redo=[]}
function autosave(){post('autosave',{id:projectId,value:project})}
function change(fn,rebuild=true){
 snapshot();fn();autosave()
 if(rebuild)render()
}
function switchProject(p,id){
 project=clone(p);projectId=id;clock=0;playing=false;layerIndex=project.layers.length-1;undo=[];redo=[];loadedDraft=true;go(studioPage)
}
function addLayer(l){change(()=>{project.layers.push(l);layerIndex=project.layers.length-1})}
const priorActions=actions
actions=w=>w.kind==='Audio'?btn('Add to Studio','asset','primary','plus',w.id):priorActions(w)+(w.project?btn('Edit in Studio','studio','','',w.id)+btn('Export','export','','',w.id):'')
handlers.studio=w=>{$('dialog').close();switchProject(w.project,w.id)}
handlers.create=()=>go(studioPage)
handlers.newScene=()=>switchProject(Scene.project(),null)
handlers.saveScene=()=>{
 const thumb=document.createElement('canvas');thumb.width=480;thumb.height=270
 thumb.getContext('2d').drawImage($('#canvas'),0,0,480,270)
 post('project',{id:projectId,value:project,jpeg:thumb.toDataURL('image/jpeg',.8).split(',')[1]})
}
handlers.addLayer=(_,kind)=>addLayer(Scene.layer(kind))
handlers.asset=w=>{
 $('dialog').close()
 if(page!==studioPage){loadedDraft=true;go(studioPage)}
 addLayer(Scene.layer(w.kind==='Animation'?'Image':w.kind,w.name,w.id+'/'+encodeURIComponent(w.entry)))
}
handlers.layer=(_,i)=>{layerIndex=+i;render()}
handlers.undo=()=>{if(undo.length){redo.push(project);project=undo.pop();layerIndex=project.layers.length-1;autosave();render()}}
handlers.redo=()=>{if(redo.length){undo.push(project);project=redo.pop();layerIndex=project.layers.length-1;autosave();render()}}
handlers.duplicate=()=>{const l=clone(currentLayer());l.name+=' copy';addLayer(l)}
handlers.deleteLayer=()=>change(()=>{project.layers.splice(layerIndex,1);layerIndex=Math.min(layerIndex,project.layers.length-1)})
handlers.reorder=(_,d)=>{
 let i=layerIndex+Number(d)
 if(i>=0&&i<project.layers.length)change(()=>{project.layers.splice(i,0,...project.layers.splice(layerIndex,1));layerIndex=i})
}
handlers.key=()=>{
 const l=currentLayer(),time=+clock.toFixed(2)
 change(()=>{l.keys=l.keys.filter(k=>k.time!==time);l.keys.push(Scene.key(l,time,$('#easing').value));l.keys.sort((a,b)=>a.time-b.time)})
}
handlers.delKey=(_,i)=>change(()=>currentLayer().keys.splice(+i,1))
handlers.jump=(_,i)=>{clock=currentLayer().keys[+i].time;playing=false;render()}
handlers.playScene=()=>{playing=!playing;if(playing&&clock>=project.duration)clock=0;$('#playScene').textContent=playing?'Pause':'Play';previous=performance.now();drawScene()}
handlers.particles=(_,preset)=>change(()=>Object.assign(currentLayer(),({
 Snow:{count:350,rate:40,lifetime:10,size:5,speed:62,gravity:3,direction:85,color:'#e6f8ff'},
 Sparks:{count:230,rate:80,lifetime:3,size:4,speed:130,gravity:16,direction:-75,color:'#ffac58'},
 Dust:{count:170,rate:12,lifetime:16,size:3,speed:12,gravity:0,direction:-90,color:'#ffe3b0'}
})[preset]))
function field(obj,k,label,type='number',min=-10000,max=10000){
 const val=obj[k],attr=`data-${obj===project?'scene':'prop'}="${k}"`
 return `<label>${label}${Array.isArray(type)?`<select ${attr}>${choices(type,val)}</select>`:
 `<input ${attr} type="${type}" ${type==='checkbox'?(val?'checked':''):`value="${esc(val)}"`} ${type==='number'?`min="${min}" max="${max}" step="any"`:''}>`}</label>`
}
function properties(l){
 if(!l)return '<p>Select an asset or add a layer.</p>'
 const f=(...args)=>field(l,...args)
 let fields=f('name','Name','text')+f('visible','Visible','checkbox')+f('locked','Locked','checkbox')
 if(l.locked)return fields
 fields+=`<div class="row">${btn('↑','reorder','','',1)}${btn('↓','reorder','','',-1)}${btn('Copy','duplicate')}${btn('Delete','deleteLayer')}</div>`+
 f('x','X (%)')+f('y','Y (%)')+f('scale','Scale','number',.01,100)+f('rotation','Angle (°)')+f('opacity','Opacity','number',0,1)
 if(['Text','Shape','Particles','Audio'].includes(l.kind))fields+=f('color','Color','color')
 if(l.kind==='Text')fields+=f('text','Text','text')+f('size','Font size','number',1,500)
 if(l.kind==='Shape')fields+=f('shape','Shape',['Circle','Rectangle'])
 if(l.kind==='Audio')fields+=f('style','Graph',['Spectrum','Waveform'])
 if(l.kind==='Model')fields+=f('spin','Spin')+f('light','Light','number',0,15)+f('cameraX','Camera X')+f('cameraY','Camera Y')+f('cameraZ','Camera Z','number',1,20)+f('sky','Sky light','color')+f('shadows','Shadows','checkbox')
 if(l.kind==='Particles')fields+=`<div class="row">${['Dust','Snow','Sparks'].map(p=>btn(p,'particles','','',p)).join('')}</div>`+
 f('count','Count','number',0,2500)+f('rate','Emission/s','number',1,500)+f('lifetime','Lifetime','number',.1,120)+f('speed','Speed')+f('direction','Direction')+f('gravity','Gravity')+f('size','Size','number',.1,90)
 if(['Text','Shape','Particles'].includes(l.kind))fields+=f('sync','Audio sync','checkbox')+f('band','Band',['Bass','Mid','High'])
 return fields
}
views[studioPage]=()=>{
 const p=project,l=currentLayer(),f=(...args)=>field(p,...args)
 return `<div class="row" style="margin-bottom:12px">
 <input data-scene="projectName" style="flex:1" value="${esc(p.projectName)}">
 ${btn('New','newScene')}${btn('Open .luma','portable')}${btn('Undo','undo')}${btn('Redo','redo')}${btn('Save project','saveScene','primary')}
 </div>
 <div id="studio">
 <div class="tools"><h3>Layers</h3><div class="row">${['Text','Shape','Particles'].map(k=>btn(k,'addLayer','','',k)).join('')}</div>
 <h3>Library assets</h3>${items.filter(w=>['Image','Animation','Audio','Video','Model'].includes(w.kind)).map(w=>btn(w.name,'asset','','plus',w.id)).join('')}
 <small>Audio layers analyze imported files only. Studio preview is muted.</small>
 <h3>Scene</h3>${f('background','Backdrop','color')+f('duration','Seconds','number',1,3600)+f('speed','Speed','number',.1,8)+f('fps','FPS','number',1,120)+f('loop','Loop','checkbox')+f('width','Width','number',16,8192)+f('height','Height','number',16,8192)}</div>
 <div><div class="work"><canvas id="canvas" width="${Math.min(1280,p.width)}" height="${Math.min(1024,Math.round(Math.min(1280,p.width)*p.height/p.width))}"></canvas></div>
 <div class="row" style="margin-block:10px"><button data-act="playScene" id="playScene">${playing?'Pause':'Play'}</button><input type="range" id="scrub" min="0" max="${+p.duration}" value="${clock}" step=".01" style="flex:1"><small id="time"></small></div>
 ${l&&!l.locked?`<div class="row"><select id="easing">${choices(['Linear','Ease-in','Ease-out','Ease-in-out','Cubic','Bounce','Elastic'],l.keys.find(k=>k.time===clock)?.ease)}</select>${btn('Add / replace key','key')}</div>
 <div class="row" style="margin-top:10px">${l.keys.map((k,i)=>btn('◆ '+k.time+'s','jump','','',i)+btn('','delKey','bare','close',i)).join('')}</div>`:''}
 <p style="margin-top:14px">Drag on the canvas to position the selected layer. Scrub, edit properties and add a key to animate.</p></div>
 <div class="tools"><h3>Layer stack</h3>${p.layers.map((a,i)=>btn(a.name,'layer',i===layerIndex?'primary':'','',i)).reverse().join('')}
 <h3>Properties</h3>${properties(l)}</div>
 </div>`
}
function drawScene(now){
 cancelAnimationFrame(loopId)
 if(!stageView)return
 if(playing)loopId=requestAnimationFrame(drawScene)
 if(now&&now-previous<1000/project.fps-1)return
 if(now){clock+=Math.min(120,now-previous)/1000*project.speed;previous=now}
 if(clock>project.duration){
  if(project.loop)clock%=project.duration
  else{playing=false;clock=project.duration;$('#playScene').textContent='Play'}
 }
 $('#scrub').value=clock;$('#time').textContent=clock.toFixed(2)+' s'
 stageView.paint(clock,playing,project.speed,0,editingKey?currentLayer():null)
}
const beforeStudio=afterRender
afterRender=()=>{
 beforeStudio()
 cancelAnimationFrame(loopId)
 stageView?.dispose();stageView=null
 if(page!==studioPage){playing=false;return}
 if(!loadedDraft){loadedDraft=true;post('loadDraft')}
 const canvas=$('#canvas')
 stageView=new Scene.Stage(canvas,project,x=>'https://media.invalid/'+x,toast)
 stageView.limits=settings
 stageView.prepare().then(drawScene).catch(e=>toast(e.message))
 $('#scrub').oninput=e=>{playing=false;$('#playScene').textContent='Play';clock=+e.target.value;drawScene()}
 let drag=false
 canvas.onpointerdown=e=>{if(currentLayer()&&!currentLayer().locked){snapshot();drag=true;canvas.setPointerCapture(e.pointerId)}}
 canvas.onpointermove=e=>{
  if(!drag)return
  const rect=canvas.getBoundingClientRect(),l=currentLayer()
  l.x=+((e.clientX-rect.left)/rect.width*100).toFixed(1);l.y=+((e.clientY-rect.top)/rect.height*100).toFixed(1)
  $('[data-prop="x"]').value=l.x;$('[data-prop="y"]').value=l.y
  editingKey=true;drawScene();editingKey=false
 }
 canvas.onpointerup=()=>{if(drag){drag=false;autosave()}}
}
document.addEventListener('change',e=>{
 const el=e.target,k=el.dataset.prop||el.dataset.scene
 if(!k||!el.reportValidity())return
 const obj=el.dataset.scene?project:currentLayer()
 change(()=>obj[k]=el.type==='checkbox'?el.checked:el.type==='number'?+el.value:el.value,false)
 if(['duration','width','height','locked'].includes(k))render()
 else{editingKey=true;drawScene();editingKey=false}
})
chrome.webview.addEventListener('message',({data})=>{
 if(data.draft&&page===studioPage)switchProject(data.draft.value,data.draft.id)
 if(data.savedProject)projectId=data.savedProject
 if(data.openProject){let w=items.find(x=>x.id===data.openProject);if(w)switchProject(w.project,w.id)}
})
