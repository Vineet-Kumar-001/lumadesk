nav.splice(nav.indexOf('Monitor Manager'),0,'Playlists')
const optionsFor=(list,id)=>list.map(x=>`<option value="${x.id}" ${x.id===id?'selected':''}>${esc(x.name)}</option>`).join('')
const playable=()=>items.filter(w=>w.kind!=='Audio')
let listId,dragIndex
const currentList=()=>state.playlists.find(p=>p.id===listId)||state.playlists.at(-1)
views.Playlists=()=>{
 let p=currentList()
 return `<div class="row" style="margin-bottom:15px"><select id="listId">${optionsFor(state.playlists,p?.id)}</select>${btn('New playlist','newList','','plus')}<div class="spacer"></div>
 <select id="displayList">${targetOptions(selectedTarget())}</select></div>`+
 (p?panel(esc(p.name)+(p.target?' · Running':''),`<div class="row">
 <input id="listName" value="${esc(p.name)}"><select id="order">${choices(['Sequential','Shuffle','Random'],p.order)}</select>
 <label><input type="checkbox" id="repeat" ${p.repeat?'checked':''}>Repeat</label>
 ${btn(p.target?'Stop':'Play',p.target?'stopList':'playList','primary','',p.id)}${btn('Delete','deleteList','bare','',p.id)}</div>
 <div class="row"><select id="newItem">${optionsFor(playable())}</select>${btn('Add wallpaper','addItem','','plus')}</div>
 ${p.items.map((x,i)=>`<div class="row track" draggable="true" data-index="${i}"><span>⠿</span><span>${i+1}. ${esc(items.find(w=>w.id===x.id)?.name||'Unavailable')}</span><div class="spacer"></div>
 <input type="number" min="5" max="604800" data-duration="${i}" value="${x.seconds}"> seconds
 ${btn('↑','upTrack','','',i)}${btn('↓','downTrack','','',i)}${btn('','removeTrack','bare','close',i)}</div>`).join('')}`):'')+
 panel('Schedule',`<p>Rules run on local time. A matching theme takes precedence. Use the target above to choose a display.</p>
 ${state.schedules.map((r,i)=>`<div class="row">${esc(r.type==='Clock'?r.time:r.type)} · ${esc(targetList().find(x=>x[0]===r.target)?.[1]||'Disconnected')} · ${esc([...items,...state.playlists].find(x=>x.id===r.id)?.name||'Unavailable')}${btn('Remove','removeRule','bare','',i)}</div>`).join('')}
 <div class="row"><select id="ruleType">${choices(['Clock','Light','Dark','Sunrise','Sunset'],'Clock')}</select>
 <input id="when" type="time" value="06:00"><select id="scheduled">${optionsFor([...playable(),...state.playlists])}</select>${btn('Add rule','rule','','plus')}</div>
 <div class="row" id="location" style="display:none"><label>Latitude<input type="number" id="lat" min="-90" max="90" step="any" required></label><label>Longitude<input id="lon" type="number" min="-180" max="180" step="any" required></label></div>`)
}
function saveList(value=currentList()){post('playlist',{value,id:value.id})}
handlers.newList=()=>{listId=null;saveList({name:'Playlist '+(state.playlists.length+1),items:[]})}
handlers.addItem=()=>{if($('#newItem').value){currentList().items.push({id:$('#newItem').value,seconds:300});saveList()}}
function moveTrack(i,j){
 let list=currentList().items
 if(j<0||j>=list.length)return
 list.splice(j,0,...list.splice(i,1));saveList()
}
handlers.upTrack=(_,i)=>moveTrack(+i,+i-1)
handlers.downTrack=(_,i)=>moveTrack(+i,+i+1)
handlers.removeTrack=(_,i)=>{currentList().items.splice(i,1);saveList()}
handlers.rule=()=>{
 const type=$('#ruleType').value
 if(type.startsWith('Sun')&&(!$('#lat').reportValidity()||!$('#lon').reportValidity()))return
 if(!$('#scheduled').value)return
 state.schedules.push({type,target:selectedTarget(),time:$('#when').value,id:$('#scheduled').value,latitude:+$('#lat').value,longitude:+$('#lon').value})
 post('rules',{value:state.schedules})
}
handlers.removeRule=(_,i)=>{state.schedules.splice(i,1);post('rules',{value:state.schedules})}
document.addEventListener('change',e=>{
 let el=e.target,p=currentList()
 switch(el.id){
 case 'listId':listId=el.value;render();break
 case 'displayList':post('display',{key:el.value});break
 case 'listName':p.name=el.value;saveList();break
 case 'order':p.order=el.value;saveList();break
 case 'repeat':p.repeat=el.checked;saveList();break
 case 'ruleType':$('#when').hidden=el.value!=='Clock';$('#location').style.display=el.value.startsWith('Sun')?'flex':'none';break
 }
 if(el.dataset.duration&&el.reportValidity()){p.items[+el.dataset.duration].seconds=+el.value;saveList()}
})
document.addEventListener('dragstart',e=>{dragIndex=e.target.closest('.track')?.dataset.index})
document.addEventListener('dragover',e=>{if(e.target.closest('.track'))e.preventDefault()})
document.addEventListener('drop',e=>{let i=e.target.closest('.track')?.dataset.index;if(i&&dragIndex){e.preventDefault();moveTrack(+dragIndex,+i)}})
