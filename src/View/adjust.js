const baseActions=actions
actions=w=>baseActions(w)+btn(w.kind==='Web'?'Properties':'Effects','effects','','Settings',w.id)
const fxLabels={blur:'Blur',brightness:'Brightness',contrast:'Contrast',saturation:'Saturation',grayscale:'Grayscale',grade:'Hue',vignette:'Vignette',grain:'Film grain',parallax:'Parallax',depth:'Depth',ambient:'Ambient light',glow:'Glow',bloom:'Bloom',rain:'Rain',snow:'Snow',fog:'Fog',particles:'Particles',water:'Water ripples',rays:'Light rays',aberration:'RGB fringe',zoom:'Slow zoom',cinematic:'Drift'}
let working={}
handlers.effects=w=>{
 selected=w;working=structuredClone(w.effects)
 showFx()
}
function showFx(){
 const d=$('dialog'),web=selected.kind==='Web'
 const fields=web?{speed:'Speed',intensity:'Intensity',particles:'Particle count',brightness:'Brightness',opacity:'Opacity'}:fxLabels
 d.innerHTML=`<div class="stack"><div class="row"><h2>${esc(selected.name)}</h2><div class="spacer"></div>${btn('','cancelFx','bare','close')}</div>
 <div class="row"><select id="preset"><option value="">Load preset</option>${choices(Object.keys(settings.presets),'')}</select><input placeholder="Preset name" id="presetName">${btn('Save preset','preset')}</div>
 <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px 26px">${Object.entries(fields).map(([k,label])=>`<label>${label}<input data-fx="${k}" type="range" min="${['brightness','contrast','saturation','grade'].includes(k)?-100:0}" value="${+working[k]||0}" title="${+working[k]||0}" style="width:47%"></label>`).join('')}
 ${web?`<input data-fx="text" placeholder="Custom text" value="${esc(working.text)}"><input type="color" data-fx="color" value="${esc(working.color||'#947aff')}">`:''}</div>
 <div class="row">${btn('Reset','resetFx')}${btn('Preview changes','previewFx')}<div class="spacer"></div>${btn('Save changes','saveFx','primary')}</div></div>`
 d.showModal()
 $('#preset').onchange=e=>{if(e.target.value){working=structuredClone(settings.presets[e.target.value]);showFx()}}
 all('[data-fx]').forEach(el=>el.oninput=()=>{working[el.dataset.fx]=el.type==='range'?+el.value:el.value;el.title=el.value})
}
handlers.preset=()=>{const n=$('#presetName').value.trim();if(n){settings.presets[n]=structuredClone(working);post('settings',{value:settings});showFx()}}
handlers.resetFx=()=>{working={};showFx()}
handlers.previewFx=()=>post('previewFx',{id:selected.id,value:working})
handlers.cancelFx=()=>{$('dialog').close();post('preview')}
handlers.saveFx=()=>{$('dialog').close();post('effects',{id:selected.id,value:working})}
