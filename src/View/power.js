const playbackView=views.Settings
views.Settings=()=>panel('Engine',toggle('startup','Start with Windows and restore assignments')+
 number('fps','Frame limit (1–240 FPS)',1,240)+`<div class="row">${[15,24,30,60].map(f=>btn(f+' FPS','fps','','',f)).join('')}</div>`+
 selectPref('quality','Render quality',['Low','Medium','High','Ultra','Custom'])+(settings.quality==='Custom'?number('customQuality','Resolution scale (%)',25,100):'')+
 toggle('adaptive','Adapt effects and quality to system load')+
 number('batteryFps','On battery • adaptive FPS limit',1,240)+
 number('saverFps','Battery saver • adaptive FPS limit',1,240)+
 '<p>Automatic pause takes priority over these limits. The preferred FPS stays saved.</p>')+
 panel('Effect quality',effectControls())+
 panel('Pause automatically',toggle('fullscreen','Fullscreen application or game')+toggle('batterySaver','Battery saver')+
 toggle('onBattery','Running on battery')+toggle('lock','Session locked')+toggle('displayOff','Screen off')+toggle('idle','No keyboard or mouse input')+number('idleMinutes','Idle minutes',1,1440))+
 playbackView()+panel('Local storage','<p style="overflow-wrap:anywhere">'+esc(extra.root)+'</p><div class="row">'+btn('Back up library','backup')+btn('Switch to backup','restore')+btn('Copy & switch location','relocate')+btn('Clear cache on restart','cache')+'</div>')+panel('Global shortcuts','<p>Ctrl + Alt and one letter or digit. Leave blank to disable.</p>'+
 ['pause','resume','next','previous','random','mute'].map(k=>`<label>${k}<input maxlength="1" data-key="${k}" value="${esc(settings.shortcuts[k])}"></label>`).join(''))
handlers.fps=(_,id)=>post('settings',{value:{...settings,fps:+id}})
document.addEventListener('change',e=>{if(e.target.dataset.key){settings.shortcuts[e.target.dataset.key]=e.target.value.toUpperCase();post('settings',{value:settings})}})
function effectControls(){
 const names={...fxLabels,visualizer:'Audio visualizer'}
 return '<p>Choose how much detail to keep for each enabled effect. Zero disables it. Set intensity on the wallpaper itself.</p><div class="fxQuality">'+
 Object.entries(names).map(([key,label])=>`<label>${label}<input type="number" min="0" max="100" aria-label="${label} quality percent" data-cost="${key}" value="${settings.effectQuality?.[key]??100}">%</label>`).join('')+'</div>'
}
document.addEventListener('change',e=>{
 const input=e.target,key=input.dataset.cost
 if(!key||!input.reportValidity()||!input.value)return
 settings.effectQuality={...settings.effectQuality,[key]:Number(input.value)}
 post('settings',{value:settings})
})
