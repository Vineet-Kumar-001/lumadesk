'use strict'
nav.splice(nav.indexOf('Settings'),0,'Performance')
paths.Performance='M2 13H7L10 4L14 20L17 11H22'
let usage=null
const histories=new Map()
const digits=(n,d=1,s='')=>Number.isFinite(n)?n.toFixed(d)+s:'—'
const percent=n=>digits(n,1,'%')
const dimensions=(w,h)=>w&&h?w+' × '+h:'—'
const perfGroups=m=>[['Application',m.manager],['Wallpaper hosts',m.host],['WebView2',m.webView]]
function totalUse(m,k){
 const groups=perfGroups(m).map(g=>g[1]).filter(g=>g.count)
 if(!groups.length||groups.some(g=>g[k]==null))return null
 return groups.reduce((n,g)=>n+g[k],0)
}
function limitation(r){
 if(!r?.ready||r.staticFrame||r.status==='Paused'||r.fps==null||r.elapsed<3000)return ''
 const speed=settings.speed,expected=r.sourceFps*speed
 if(expected&&expected<r.target-.8&&r.fps>=expected*.94)
  return digits(r.sourceFps,2)+' FPS source at '+speed+'× speed gives about '+digits(expected,1)+' FPS.'
 if(r.fps<r.target*.95)return 'Below the '+r.target+' FPS target. Check the source rate, playback speed and effects.'
 return ''
}
function trace(key,r){
 const samples=histories.get(key)?.points||[]
 if(samples.length<2)return ''
 const stop=samples.at(-1)[0],peak=Math.max(r.target,1,...samples.map(s=>s[1]))*1.12
 const y=v=>58-54*v/peak
 let d=''
 samples.forEach(([t,v],i)=>{d+=(i&&t-samples[i-1][0]<2800?'L':'M')+(600+(t-stop)/100)+' '+y(v)})
 return `<svg class="cadence" viewBox="0 0 600 62" preserveAspectRatio="none" role="img" aria-label="FPS over the last minute">
 <path class="goal" d="M0 ${y(r.target)}H600"/><path d="${d}"/></svg>
 <div class="traceKey"><small>Last 60 seconds</small><small>Dashed line · ${r.target} FPS limit</small></div>`
}
const stat=(title,value,unit='')=>`<div><small>${title}</small><strong>${value}<small> ${unit}</small></strong></div>`
function outputCard(key,r){
 const label=key==='preview'?'Preview':targetList().find(([id])=>id===key)?.[1]||'Desktop'
 const item=items.find(w=>w.id===r.itemId)
 const backend=r.backend||'Waiting for renderer'
 const video=item?.kind==='Video'||r.decoder
 const mode=r.staticFrame?'Still':backend.includes('rAF')?'Callbacks / s':backend.includes('direct')?'Presented FPS':'Draws / s'
 const decoder=r.decoder?(r.decoder+(r.platformDecoder===true?' · platform':r.platformDecoder===false?' · software':'')):'Unavailable'
 const reason=[r.error,r.adjustment,backend.includes('motion effects off')?'Adaptive mode paused video motion effects':'',limitation(r)].filter(Boolean).join(' · ')
 const detail=(name,value)=>`<dt>${name}</dt><dd>${esc(value)}</dd>`
 return `<div class="panel surface">
 <div class="row"><strong>${esc(label)}</strong><span class="outName" title="${esc(item?.name)}">${esc(item?.name)}</span><div class="spacer"></div><span class="state">${esc(r.suspended?'Suspended':r.status)}</span></div>
 ${reason?'<div class="notice">'+esc(reason)+'</div>':''}
 <div class="totals">${stat(mode,r.staticFrame?'Held':digits(r.fps,2))}${stat('Mean interval',digits(r.frameMs,2),'ms')}${stat('P95 interval',digits(r.p95Ms,2),'ms')}${stat('Video drops',digits(r.dropped,0))}</div>
 ${trace(key,r)}
 <dl>${detail('Source',dimensions(r.sourceWidth,r.sourceHeight)+(r.sourceFps?' · ~'+digits(r.sourceFps,2)+' FPS':''))}
 ${detail('Display surface',dimensions(r.outputWidth,r.outputHeight))}
 ${detail('Effective settings',r.target?r.quality+' · '+r.target+' FPS · '+digits(1000/r.target,2,' ms budget'):'—')}
 ${detail('Renderer',backend)}${video?detail('Video decoder',decoder):''}
 ${r.graphics?detail('WebGL adapter',r.graphics):''}</dl>
 <small>${r.staticFrame?'The image is retained between changes.':backend.includes('rAF')?'Page animation callbacks measure scheduling only.':video?'Drops are browser video counters since load. The capped canvas can intentionally skip frames.':'Draw counts measure work submitted by the player.'}</small></div>`
}
function processPanel(m){
 if(!m)return '<p>Waiting for process counters…</p>'
 const totals={count:perfGroups(m).reduce((a,[,g])=>a+g.count,0)}
 for(const key of ['cpu','workingMb','privateMb'])totals[key]=totalUse(m,key)
 return `<div class="panel"><div class="row"><h2>Resources</h2><div class="spacer"></div><small>${m.saver?'Battery saver':m.battery?'On battery':'Plugged in'}</small></div>
 <table><thead><tr><th>Process group</th><th>Count</th><th>CPU</th><th>Working MiB</th><th>Private MiB</th></tr></thead>
 <tbody>${[...perfGroups(m),['Total',totals]].map(([label,g])=>`<tr><td>${label}</td><td>${g.count}</td><td>${percent(g.cpu)}</td><td>${digits(g.workingMb)}</td><td>${digits(g.privateMb)}</td></tr>`).join('')}</tbody></table>
 <div class="totals">${stat('App GPU',percent(m.gpu?.appBusy))}${stat('Video decode',percent(m.gpu?.videoDecode))}${stat('System GPU',percent(m.system.gpu))}${stat('System CPU',percent(m.system.cpu))}</div>
 <small>GPU shows the busiest engine per group. Working sets can count shared pages more than once. A dash means the counter is unavailable.</small></div>`
}
function perfContent(){
 return `<div class="row prefLine">Preferred source · ${dimensions(settings.preferredWidth,settings.preferredHeight)} &nbsp; / &nbsp; ${settings.fps} FPS &nbsp; / &nbsp; ${esc(settings.quality)}
 <div class="spacer"></div>${settings.adaptive?'Adaptive':'Fixed'}</div>`+
 (Object.keys(reports).length?Object.entries(reports).map(([k,r])=>outputCard(k,r)).join(''):'<div class="panel">No active wallpaper.</div>')+processPanel(usage)
}
views.Performance=()=>'<div id="perf">'+perfContent()+'</div>'
chrome.webview.addEventListener('message',({data})=>{
 if(!settings||!data.reports)return
 usage=data.usage
 const now=performance.now()
 for(const key of histories.keys())if(!reports[key])histories.delete(key)
 for(const [key,r] of Object.entries(reports)){
  let h=histories.get(key)
  if(!h||h.id!==r.itemId)histories.set(key,h={id:r.itemId,points:[]})
  if(r.fps!=null&&!r.staticFrame)h.points.push([now,r.fps])
  while(h.points.length&&now-h.points[0][0]>60000)h.points.shift()
 }
 if($('#perf'))$('#perf').innerHTML=perfContent()
 const r=reports[selectedTarget()]||Object.values(reports)[0]
 if(usage&&$('#usage')){
  const warning=[r?.adjustment,r?.backend?.includes('motion effects off')?'Motion effects paused':'',limitation(r)].filter(Boolean).join(' · ')
  $('#usage').innerHTML=`${percent(totalUse(usage,'cpu'))} CPU · ${digits(totalUse(usage,'workingMb'),0)} MiB${warning?'<br><span class="alert">'+esc(warning)+'</span>':''}`
 }
})
