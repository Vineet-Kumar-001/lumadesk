nav.splice(-1,0,'Monitor Manager')
const selectedTarget=()=>settings.mode==='individual'?settings.target:settings.mode
const targetList=()=>[['all','All displays'],['span','Span displays'],...extra.displays.map((m,i)=>[m.id,'Display '+(i+1)])]
const targetOptions=target=>targetList().map(([id,name])=>`<option value="${esc(id)}" ${target===id?'selected':''}>${name}</option>`).join('')
afterRender=()=>{
 if(['Home','My Wallpapers','Explore Local Library','Monitor Manager'].includes(page)){
  $('#target').innerHTML=`<select id="display" aria-label="Wallpaper target">${targetOptions(selectedTarget())}</select>`
  $('#display').onchange=e=>post('display',{key:e.target.value})
 }
}
views['Monitor Manager']=()=>{
 const ds=extra.displays,bs=ds.map(m=>m.bounds)
 const left=Math.min(...bs.map(b=>b.x)),top=Math.min(...bs.map(b=>b.y))
 const w=Math.max(...bs.map(b=>b.x+b.width))-left,h=Math.max(...bs.map(b=>b.y+b.height))-top
 return panel('Display arrangement',`<div style="height:165px;position:relative;aspect-ratio:${w}/${h};max-width:100%;margin:auto">${ds.map((m,i)=>{
  const b=m.bounds
  return `<button data-act="screen" data-id="${esc(m.id)}" style="font-size:27px;position:absolute;left:${(b.x-left)*100/w}%;top:${(b.y-top)*100/h}%;width:${100*b.width/w}%;height:${100*b.height/h}%;border:2px solid ${selectedTarget()===m.id?'var(--accent)':'var(--line)'}">${i+1}</button>`
 }).join('')}</div><p>Choose a display above, then apply a wallpaper from your library. All displays mirrors one wallpaper. Span uses the entire desktop.</p>`)+ds.map((m,i)=>{
 const b=m.bounds,a=state.assignments[m.id]||{},id=(settings.mode==='individual'?a:state.assignments[settings.mode])?.id
 return panel((i+1)+' · '+esc(m.name)+(m.primary?'  ·  Primary':''),
 `<p>${b.width} × ${b.height}  ·  ${m.hz} Hz  ·  ${m.dpi} DPI  ·  ${m.orientation}  ·  (${b.x}, ${b.y})</p>
 <h3>${esc(items.find(w=>w.id===id)?.name||'Unassigned')}</h3>
 <div class="row" id="mon${i}"><label>Enabled<input type="checkbox" ${a.disabled?'':'checked'}></label><label>FPS<input type="number" min="0" max="240" value="${a.fps||0}"></label>
 <label>Volume<input type="number" min="-1" max="100" value="${a.volume??-1}"></label>
 <select>${choices(['Default','Low','Medium','High','Ultra'],a.quality)}</select>${btn('Save & select','setMonitor','','',i)}</div>
 <small>FPS 0 and volume −1 use global settings. Span uses global controls.</small>`)
 }).join('')
}
handlers.screen=(_,key)=>post('display',{key})
handlers.setMonitor=(_,i)=>{
 const [enabled,fps,volume,quality]=all('#mon'+i+' input,#mon'+i+' select')
 if(!fps.reportValidity()||!volume.reportValidity())return
 const key=extra.displays[i].id
 post('display',{key,value:{...state.assignments[key],disabled:!enabled.checked,fps:+fps.value,volume:+volume.value,quality:quality.value==='Default'?'':quality.value}})
}
