const assert=require('node:assert/strict')
const scene=require('../src/View/Player/scene.js')
const l=scene.layer('Text')
l.x=0;l.color='#000000';l.cameraZ=2
l.keys.push(scene.key(l,0,'Linear'))
l.x=100;l.color='#ffffff';l.cameraZ=4
l.keys.push(scene.key(l,4,'Linear'))
const middle=scene.sample(l,2)
assert.equal(middle.x,50)
assert.equal(middle.cameraZ,3)
assert.equal(middle.color,'#808080')
assert.equal(scene.sample(l,-1).x,0)
assert.equal(scene.sample(l,9).x,100)
for(const mode of ['Linear','Ease-in','Ease-out','Ease-in-out','Cubic','Elastic','Bounce']){
 assert.equal(scene.ease(0,mode),0)
 assert.equal(scene.ease(1,mode),1)
 for(let i=0;i<100;i++)assert(Number.isFinite(scene.ease(i/100,mode)))
}
const p=scene.project()
p.layers.push(l)
assert.deepEqual(JSON.parse(JSON.stringify(p)).layers[0].keys,l.keys)
console.log('PASS Studio interpolation, boundaries, easing and keyframe serialization')
