'use strict'
// The deadline follows the original phase. Missed slots are skipped without queuing work.
class Deadline {
 constructor(){this.next=0}
 due(now,fps){
  const step=1000/fps
  if(this.next===0||now-this.next>step*4)this.next=now
  if(now+.6<this.next)return false
  this.next+=step*Math.max(1,Math.floor((now+.6-this.next)/step)+1)
  return true
 }
}
// Container timestamps may alternate between 16 and 17 ms for 60 Hz content.
// Ignore discontinuities before averaging to preserve fractional cadence.
function estimateRate(gaps){
 const a=gaps.slice().sort((x,y)=>x-y)
 const median=a[Math.floor(a.length/2)]
 const steady=a.filter(t=>t>0&&Math.abs(t-median)<=Math.max(.0011,median*.12))
 return steady.length?Math.round(1000*steady.length/steady.reduce((x,y)=>x+y,0))/1000:null
}
class FrameMeter {
 constructor(){
  this.gaps=new Float64Array(480);this.counts=new Uint32Array(480)
  this.clear()
 }
 clear(){
  this.total=0;this.first=this.last=null;this.pos=this.entries=this.unobserved=0
 }
 mark(t,frames=1){
  if(this.last===null){this.first=this.last=t;return}
  if(t<=this.last||frames<=0)return
  this.gaps[this.pos]=t-this.last
  this.counts[this.pos++]=frames
  if(this.pos===this.gaps.length)this.pos=0
  this.entries=Math.min(this.entries+1,this.gaps.length)
  this.unobserved+=frames-1
  this.total+=frames;this.last=t
 }
 snapshot(now){
  const empty={frames:this.total,elapsed:this.last===null?0:this.last-this.first,missedCallbacks:this.unobserved}
  if(this.last===null)return empty
  if(now-this.last>1500)return {...empty,fps:0}
  if(this.total<3)return empty
  let remaining=3000,dt=0,n=0
  const sorted=[]
  for(let i=0;i<this.entries&&remaining>0;i++){
   const index=(this.pos-1-i+this.gaps.length)%this.gaps.length
   const value=this.gaps[index]
   dt+=value;remaining-=value;n+=this.counts[index]
   if(this.counts[index]===1)sorted.push(value)
  }
  // Include the elapsed time of every presentation, even where the JS callback was coalesced.
  const mean=dt/n
  sorted.sort((a,b)=>a-b)
  return {...empty,fps:1000/mean,frameMs:mean,p95Ms:sorted.length?sorted[Math.ceil(.95*sorted.length)-1]:null}
 }
}
if(typeof module!=='undefined')module.exports={Deadline,FrameMeter,estimateRate}
