const toggle=(key,title)=>`<label>${title}<input type="checkbox" data-pref="${key}" ${settings[key]?'checked':''}></label>`
const number=(key,title,min,max,step=1)=>`<label>${title}<input type="number" min="${min}" max="${max}" step="${step}" data-pref="${key}" value="${settings[key]}"></label>`
const choices=(values,value)=>values.map(x=>`<option ${x===value?'selected':''}>${esc(x)}</option>`).join('')
const selectPref=(key,title,values)=>`<label>${title}<select data-pref="${key}">${choices(values,settings[key])}</select></label>`
const panel=(title,content)=>`<div class="panel stack"><h2>${title}</h2>${content}</div>`
const pauseBtn=()=>settings.paused?btn('Resume','resume','','play'):btn('Pause','pause','','pause')
actions=w=>btn('Apply wallpaper','apply','primary','play',w.id)+
 
 (active()?pauseBtn():'')+btn('','random','','shuffle')+btn('','open','','folder',w.id)
handlers.apply=(w)=>{ $('dialog').close();$('dialog').innerHTML='';post('apply',{id:w.id}) }
handlers.preview=(w)=>{ $('dialog').close();$('dialog').innerHTML='';post('preview',{id:w.id}) }
views.Settings=()=>panel('Playback',
 toggle('muted','Mute audio')+number('volume','Volume (%)',0,100)+number('speed','Playback speed',.1,8,.1)+toggle('loop','Loop video')+
 selectPref('scale','Scaling',['Fill','Fit','Stretch','Center','Original resolution'])+
 '<div class="row">'+pauseBtn()+btn('Stop wallpaper','stop')+'</div>')+preferences()
let reports={}
function status(){
 const r=reports[selectedTarget()]||Object.entries(reports).find(([key])=>key!=='preview')?.[1]||reports.preview
 const text=r?.error||r?.status||'Idle'
 $('#engine').innerHTML=`<strong>${r?.ready?'<i class="dot"></i>':''}${esc(text)}</strong><br>WebView2 ${r?.fps!=null?' · '+r.fps.toFixed(1)+' FPS':''}<div id="usage"></div>`
 if($('#badge')&&active())$('#badge').textContent=text
}
chrome.webview.addEventListener('message',({data})=>{
 if(data.reports&&settings){reports=data.reports;status()}
 if(data.extra?.settings)go('Settings')
})
