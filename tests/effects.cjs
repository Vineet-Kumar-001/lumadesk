const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict')
const {Deadline}=require('../src/View/Player/pacing.js')
const f={zoom:39}
const ctx=vm.createContext({
 Deadline,window:{addEventListener(){}},document:{getElementById(){return null}},
 innerWidth:1440,innerHeight:810,devicePixelRatio:2,stage:{style:{}},
 requestAnimationFrame(){return 1},cancelAnimationFrame(){},item:{kind:'Video',effects:f},
 settings:{pressure:0,fps:60,quality:'High',adaptive:true,speed:1},sourceFps:60,paused:false,capped:false
})
const run=s=>vm.runInContext(s,ctx)
run(fs.readFileSync('src/View/Player/effects.js','utf8'))
const apply=()=>run('updateEffects(item.effects); reducedMotion')
assert.equal(apply(),false)
assert.match(ctx.stage.style.transform,/scale/)
ctx.settings.pressure=2
assert.equal(apply(),true)
assert.equal(ctx.stage.style.transform,'')
assert.equal(run('fxMoving'),false)
assert.equal(f.zoom,39)
ctx.settings.pressure=0
assert.equal(apply(),false)
run('checkMotion({elapsed:3000,fps:45},3000)')
assert.equal(run('reducedMotion'),false)
run('checkMotion({elapsed:5001,fps:45},5001)')
assert.equal(run('reducedMotion'),true)
ctx.settings.speed=.6
assert.equal(apply(),false)
run('checkMotion({elapsed:6000,fps:35},6000);checkMotion({elapsed:9000,fps:35},9000)')
assert.equal(run('reducedMotion'),false)
ctx.settings.pressure=2;ctx.settings.adaptive=false
assert.equal(apply(),false)
assert.deepEqual(f,{zoom:39})
console.log('Adaptive transform reduction, recovery, speed-aware limits and opt-out passed')
