window.onerror=(m,u,l)=>{window.lastError=m+' line '+l}
const $=s=>document.querySelector(s), all=s=>[...document.querySelectorAll(s)]
const esc=v=>String(v??'').replace(/[&<>"']/g,c=>'&#'+c.charCodeAt(0)+';')
const post=(action,data={})=>chrome.webview.postMessage({action,...data})
let state,extra,items,settings,page='Home',selected,toastTimer
const paths={
 Home:'M3 10 12 3 21 10V21H15V14H9V21H3Z',
 'My Wallpapers':'M3 4H21V20H3ZM3 17L9 11L14 16L18 12L21 15M15 8h.2',
 'Explore Local Library':'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0ZM9 15l2-5 5-2-2 5Z',
 Playlists:'M3 5H20M3 11H13M3 17H10M16 13L22 17L16 21Z',
 'Wallpaper Studio':'M3 20L15 8 18 11 6 23ZM5 3V9M2 6H8M19 1V7M16 4H22M19 16V22M16 19H22',
 'Monitor Manager':'M2 4H22V17H2ZM12 17V21M7 21H17',
 Settings:'M4 7H12M16 7H20M4 17H8M12 17H20M16 7a2 2 0 1 1-4 0 2 2 0 0 1 4 0M12 17a2 2 0 1 1-4 0 2 2 0 0 1 4 0',
 plus:'M12 4V20M4 12H20',play:'M6 3L21 12 6 21Z',pause:'M8 4V20M16 4V20',
 heart:'M12 21 3 12C-3 3 8 0 12 7 16 0 27 3 21 12Z',
 folder:'M2 5H9L12 8H22V20H2Z',shuffle:'M3 6H6C11 6 13 18 18 18H21L18 15M21 18L18 21M3 18H6L9 15M15 8L18 6H21L18 3M21 6L18 9',
 close:'M5 5L19 19M19 5L5 19'}
const icon=n=>`<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="${paths[n]}"/></svg>`
const btn=(label,action,style='',symbol='',id='')=>`<button class="${style}" data-act="${action}" data-id="${esc(id)}" title="${esc(label||action)}">${symbol?icon(symbol):''}${esc(label)}</button>`
const nav=['Home','My Wallpapers','Explore Local Library','Settings']
const views={}, handlers={}
function toast(message){
 if(!message)return
 const o=$('output')
 o.hidden=false;o.textContent=message;clearTimeout(toastTimer);toastTimer=setTimeout(()=>o.hidden=true,4500)
}
function art(w,thumb=false){
 if(w.kind==='Project')return `<img alt="${esc(w.name)}" src="https://thumb.invalid/${w.id}.jpg?v=${w.bytes}">`
 if(thumb && w.width)return `<img loading="lazy" src="https://thumb.invalid/${w.id}.jpg" alt="${esc(w.name)}">`
 if(thumb)return `<span data-art="${esc(w.id)}">${esc(w.kind)}</span>`
 if(['Image','Animation'].includes(w.kind))return `<img src="${esc(w.url)}">`
 if(w.kind==='Video')return `<video muted playsinline ${thumb?'preload="metadata"':'controls'} src="${esc(w.url)}"></video>`
 return `<strong>${esc(w.kind)}</strong>`
}
function info(w){return esc(w.kind+(w.width?'   ·   '+w.width+' × '+w.height:'')+(w.duration?'   ·   '+Math.round(w.duration)+'s':''))}
function card(w){return `<article class="card" draggable="true" data-id="${w.id}"><button class="thumb" data-act="detail" data-id="${w.id}">${art(w,true)}</button>
 ${btn('','favorite','fav '+(w.favorite?'liked':''),'heart',w.id)}
 <h3>${esc(w.name)}</h3><small>${info(w)}</small></article>`}
function strip(title,list){
 if(!list.length)return ''
 return `<div class="title"><h2>${title}</h2>${btn('View all  →','library','bare')}</div><div class="grid strip">${list.slice(0,4).map(card).join('')}</div>`
}
function active(){return items.find(w=>w.id===state.assignments[settings.mode==='individual'?settings.target:settings.mode]?.id)}
function actions(w){return btn('Open folder','open','','folder',w.id)}
function home(){
 const w=active()||items.find(w=>w.kind!=="Audio")
 return (w?`<div class="hero">${art(w,w.kind!=='Image')}<span class="glass" id="badge">${active()?'Assigned':'Library preview'}</span>
 <div><h1>${esc(w.name)}</h1><p>${info(w)}   ·   ${esc(w.category)}</p><div class="row">${actions(w)}</div></div></div>`:'')+
 strip('Recently used',items.filter(w=>w.used).sort((a,b)=>b.used.localeCompare(a.used)))+
 strip('Favorites',items.filter(w=>w.favorite))+strip('Recently imported',items)
}
$('dialog').addEventListener('cancel',()=>{if($('#presetName'))post('preview');$('dialog').innerHTML=''})
const categories=['Anime','Gaming','Nature','Space','Abstract','Minimal','Cars','Technology','Cyberpunk','Architecture','Movies','Custom']
let query='',filter=''
function library(){
 const explore=page.startsWith('Explore')
 const list=state.items.filter(w=>(filter==='Trash'?w.deleted:!w.deleted)&&
 (!filter||filter==='Trash'||(filter==='Favorites'?w.favorite:[w.category,w.kind].includes(filter)))&&
 (w.name+' '+w.tags+' '+w.category).toLowerCase().includes(query.toLowerCase()))
 return `<div class="row" style="margin-bottom:18px"><input id="search" style="flex:1" placeholder="Search names, tags and categories" value="${esc(query)}">
 <select id="filter">${['','Favorites',...new Set(items.map(w=>explore?w.category:w.kind)),'Trash'].map(x=>`<option ${x===filter?'selected':''} value="${esc(x)}">${esc(x||'All wallpapers')}</option>`).join('')}</select>
 ${btn('Import folder','folder','','folder')}${btn('','open','','folder')}</div>
 <div class="grid">${list.map(card).join('')}</div>${list.length?'':'<p>No matching wallpapers.</p>'}`
}
function preferences(){return `<div class="panel stack"><h2>Appearance</h2>
 <label>Accent color<input type="color" data-pref="accent" value="${esc(settings.accent)}"></label>
 <label>Light theme<input type="checkbox" data-pref="light" ${settings.light?'checked':''}></label></div>`}
function render(){
 document.documentElement.classList.toggle('light',settings.light)
 document.documentElement.style.setProperty('--accent',settings.accent)
 $('nav').innerHTML=nav.map(x=>btn(x,'page',x===page?'active':'',x,x)).join('')
 $('header').innerHTML=`<h1>${page}</h1><div class="spacer"></div><div id="target"></div>${page==='Home'?btn('Create','create','','Wallpaper Studio'):''}${btn('Import','import','primary','plus')}`
 $('main').innerHTML=(views[page]||library)()
 if($('#search'))$('#search').oninput=e=>{query=e.target.value;const pos=e.target.selectionStart;render();$('#search').focus();$('#search').setSelectionRange(pos,pos)}
 if($('#filter'))$('#filter').onchange=e=>{filter=e.target.value;render()}
 afterRender()
}
function afterRender(){}
Object.assign(views,{Home:home,Settings:preferences})
function detail(w){
 selected=w
 const d=$('dialog')
 d.innerHTML=`<div class="stack"><div class="row"><h2>${info(w)} ${esc(w.ratio)}</h2><div class="spacer"></div>${btn('','close','bare','close')}</div>
 ${art(w)}<input id="name" aria-label="Name" value="${esc(w.name)}">
 <div class="row"><input id="category" list="categories" value="${esc(w.category)}"><datalist id="categories">${categories.map(c=>'<option>'+c+'</option>').join('')}</datalist><input style="flex:1" id="tags" placeholder="Tags" value="${esc(w.tags)}">${btn('Save','edit')}</div>
 <div class="row">${w.deleted?'':(w.kind==='Audio'?'':btn('Preview','preview','','',w.id))+actions(w)}${btn(w.deleted?'Restore':'Move to trash','trash','bare','',w.id)}</div></div>`
 d.showModal()
}
function go(name){page=name;query=filter='';render();$('section').scrollTop=0}
document.addEventListener('click',e=>{
 const b=e.target.closest('[data-act]');if(!b)return
 const {act,id}=b.dataset,w=state.items.find(x=>x.id===id)
 if(handlers[act])return handlers[act](w,id,b)
 if(act==='page')return go(id)
 if(act==='library')return go('My Wallpapers')
 if(act==='detail')return detail(w)
 if(act==='edit')post('edit',{id:selected.id,name:$('#name').value,category:$('#category').value,tags:$('#tags').value})
 else if(act!=='close')post(act,{id})
 if(['edit','close','trash'].includes(act)){$('dialog').close();$('dialog').innerHTML=''}
})
document.addEventListener('change',e=>{
 let el=e.target
 if(el.dataset.pref&&el.reportValidity()){settings[el.dataset.pref]=el.type==='checkbox'?el.checked:el.type==='number'?+el.value:el.value;post('settings',{value:settings})}
})
const probed=new Set()
let loadingThumbs=false
async function metadata(){
 if(loadingThumbs)return
 loadingThumbs=true
 try{while(true){
 const w=items.find(w=>!w.width&&!probed.has(w.id)&&['Video','Animation','Image'].includes(w.kind))
 if(!w)break

 probed.add(w.id)
 const video=w.kind==='Video',m=video?document.createElement('video'):new Image()
 try{
 m.crossOrigin='anonymous';m.muted=true
 await new Promise((ok,fail)=>{m[video?'onloadeddata':'onload']=ok;m.onerror=fail;m.src=w.url;setTimeout(fail,12000)})
 w.width=m.videoWidth||m.naturalWidth;w.height=m.videoHeight||m.naturalHeight
 const canvas=document.createElement('canvas');canvas.width=480;canvas.height=Math.min(640,Math.max(1,480*w.height/w.width))
 canvas.getContext('2d').drawImage(m,0,0,canvas.width,canvas.height)
 const jpeg=canvas.toDataURL('image/jpeg',.86)
 for(const slot of all('[data-art]'))if(slot.dataset.art===w.id){
  const poster=new Image();poster.src=jpeg;poster.alt=w.name;slot.replaceWith(poster)
 }
 post('metadata',{id:w.id,width:w.width,height:w.height,duration:m.duration||0,jpeg:jpeg.split(',')[1]})
 canvas.width=canvas.height=1
 }catch{} finally{m.removeAttribute('src');if(video)m.load()}
 }}finally{loadingThumbs=false}
}
chrome.webview.addEventListener('message',({data})=>{
 if(data.state){
 state=data.state;settings=state.settings;items=state.items.filter(w=>!w.deleted);extra=data.extra
 render();metadata()
 }
 toast(data.error||data.note)
})
window.addEventListener('dragover',e=>{if(e.dataTransfer.types.includes('Files'))e.preventDefault()})
window.addEventListener('drop',e=>{
 e.preventDefault()
 if(e.dataTransfer.files.length)chrome.webview.postMessageWithAdditionalObjects({action:'drop'},Array.from(e.dataTransfer.files))
})

