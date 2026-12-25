// node scripts/summarize.cjs artifacts/profile-... [more profiles]
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict')
const out=path.resolve('docs/evidence'), groups=['manager','host','webView']
const mean=v=>v.length?v.reduce((x,y)=>x+y,0)/v.length:null
const rounded=x=>Number.isFinite(x)?+x.toFixed(3):null
const avg=(rows,f)=>rounded(mean(rows.map(f).filter(Number.isFinite)))
const sum=(u,k)=>groups.every(g=>Number.isFinite(u[g][k]))?groups.reduce((n,g)=>n+u[g][k],0):null
const delta=(a,b,k)=>[a[k],b[k]].every(Number.isFinite)?b[k]-a[k]:null
const results=[],raw=[]
for(const spec of process.argv.slice(2)){
 const eq=spec.indexOf('='),dir=spec.slice(eq+1)
 const mode=eq<0?path.basename(dir).split('-')[1]:spec.slice(0,eq)
 assert(/^[a-zA-Z0-9._-]+$/.test(mode))
 assert.equal(fs.readFileSync(path.join(dir,'result.txt'),'utf8').trim(),'complete')
 const phases=new Map()
 for(const line of fs.readFileSync(path.join(dir,'samples.jsonl'),'utf8').trim().split(/\r?\n/)){
  const {phase,ms,report:r,usage:u}=JSON.parse(line)
  if(!phases.has(phase))phases.set(phase,[])
  assert(r?.ready&&!r.error&&u)
  phases.get(phase).push({r,u,ms})
  const row={mode,phase,ms}
  for(const k of ['status','frames','elapsed','fps','frameMs','p95Ms','missedCallbacks','dropped','totalVideoFrames','time','target','quality','adjustment','suspended','sourceWidth','sourceHeight','outputWidth','outputHeight','sourceFps','backend','decoder','platformDecoder'])row[k]=typeof r[k]==='number'?rounded(r[k]):r[k]
  for(const g of groups)for(const k of ['count','cpu','workingMb','privateMb'])row[g+'_'+k]=u[g][k]
  Object.assign(row,{battery:u.battery,saver:u.saver,appGPU:u.gpu?.appBusy,decodeGPU:u.gpu?.videoDecode,systemGPU:u.system.gpu,systemCPU:rounded(u.system.cpu),ramPercent:u.system.memoryPercent})
  raw.push(row)
 }
 for(const [phase,rows] of phases){
  const r=rows.map(x=>x.r),u=rows.map(x=>x.u),a=r[0],b=r.at(-1)
  assert(r.every(x=>x.itemId===a.itemId&&x.window===a.window),'Item or host changed in '+phase)
  let frames=0,elapsed=0,resets=0
  for(let i=1;i<r.length;i++){
   const n=delta(r[i-1],r[i],'frames'),dt=delta(r[i-1],r[i],'elapsed')
   if(n<0||dt<0){resets++;continue}
   if(dt>0){elapsed+=dt;frames+=n}
  }
  const working=u.map(v=>sum(v,'workingMb')),priv=u.map(v=>sum(v,'privateMb'))
  const stats={mode,phase,count:rows.length,wallMs:rows.at(-1).ms-rows[0].ms,elapsed:rounded(elapsed),resets,frames,
   rate:rounded(1000*frames/elapsed),meanMs:rounded(elapsed/frames),avgP95:avg(r,v=>v.p95Ms),drops:delta(a,b,'dropped'),total:delta(a,b,'totalVideoFrames'),initialDrops:a.dropped,endDrops:b.dropped,
   cpu:avg(u,v=>sum(v,'cpu')),working:avg(working,n=>n),private:avg(priv,n=>n),peak:rounded(Math.max(...working)),first:rounded(working[0]),last:rounded(working.at(-1)),privateStart:rounded(priv[0]),privateEnd:rounded(priv.at(-1)),
   gpu:avg(u,v=>v.gpu?.appBusy),decode:avg(u,v=>v.gpu?.videoDecode),systemGPU:avg(u,v=>v.system.gpu),systemCPU:avg(u,v=>v.system.cpu),ramPercent:avg(u,v=>v.system.memoryPercent),
   batterySamples:u.filter(v=>v.battery).length,suspended:r.filter(x=>x.suspended).length,qualities:[...new Set(r.map(x=>x.quality))],graphics:b.graphics,decoder:b.decoder}
  for(const g of groups)stats[g]=Object.fromEntries(['cpu','workingMb','privateMb'].map(k=>[k,avg(u,v=>v[g][k])]))
  results.push(stats)
 }
}
assert(results.length)
fs.mkdirSync(out,{recursive:true})
fs.writeFileSync(path.join(out,'performance.json'),JSON.stringify(results,null,2)+'\n')
const csv=[Object.keys(raw[0]).join(','),...raw.map(row=>Object.values(row).map(x=>JSON.stringify(x??'')).join(','))]
fs.writeFileSync(path.join(out,'samples.csv'),csv.join('\n')+'\n')
console.table(results.map(({mode,phase,rate,meanMs,avgP95,drops,total,cpu,working,gpu,resets})=>({mode,phase,rate,meanMs,avgP95,drops,total,cpu,working,gpu,resets})))
