import * as THREE from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'

window.loadModel=async url=>{
 const loaded=await new GLTFLoader().loadAsync(url)
 const scene=new THREE.Scene(),object=loaded.scene
 const renderer=new THREE.WebGLRenderer({alpha:true,antialias:true,preserveDrawingBuffer:true})
 renderer.setSize(720,720)
 renderer.shadowMap.enabled=true
 const camera=new THREE.PerspectiveCamera(42,1,.01,100)
 const box=new THREE.Box3().setFromObject(object),size=box.getSize(new THREE.Vector3()),center=box.getCenter(new THREE.Vector3())
 const scale=2/Math.max(.001,size.x,size.y,size.z)
 object.scale.multiplyScalar(scale)
 object.position.sub(center.multiplyScalar(scale))
 object.traverse(o=>{if(o.isMesh){o.castShadow=true;o.receiveShadow=true}})
 const pivot=new THREE.Group()
 pivot.add(object);scene.add(pivot)
 const sun=new THREE.DirectionalLight(0xffeedb,3)
 sun.position.set(3,4,2);sun.castShadow=true
 const hemi=new THREE.HemisphereLight(0xddeeff,0x5e5870,1.8)
 const floor=new THREE.Mesh(new THREE.PlaneGeometry(12,12),new THREE.ShadowMaterial({opacity:.35}))
 floor.rotation.x=-Math.PI/2;floor.position.y=-1;floor.receiveShadow=true
 scene.add(sun,hemi,floor)
 let mixer=new THREE.AnimationMixer(object)
 for(const clip of loaded.animations)mixer.clipAction(clip).play()
 return {draw(t,l){
  camera.position.set(l.cameraX||0,l.cameraY||0,l.cameraZ||3.6);camera.lookAt(0,0,0)
  sun.intensity=l.light??3;hemi.color.set(l.sky||'#ddeeff');floor.visible=!!l.shadows
  pivot.rotation.y=t*(l.spin??.4)
  mixer.setTime(t);renderer.render(scene,camera)
  return renderer.domElement
 },dispose(){
  object.traverse(o=>{if(o.isMesh){o.geometry.dispose();for(let m of [o.material].flat()){m.map?.dispose();m.dispose()}}})
  renderer.dispose();renderer.forceContextLoss()
 }}
}
