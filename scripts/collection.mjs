import {writeFileSync,mkdirSync} from 'node:fs'
mkdirSync('src/View/Collection',{recursive:true})
const themes=[
 ['Alpine afterglow','#171e56','#ec8399','#ffca96','#28204d','#090e27',.69],
 ['Boreal drift','#070f29','#138b99','#b0ffda','#144565','#031126',.48],
 ['Copper dunes','#54204d','#ff8448','#ffd286','#9e3735','#320d2e',.76],
 ['Lilac moon','#24255d','#977fd4','#ffbdcf','#493e85','#120e32',.62],
 ['Pacific blue','#0b306b','#4dadde','#d7f7ff','#11539b','#041b40',.57]
]
let seed=78
const rand=()=> (seed=seed*16807%2147483647)/2147483647
for(const [name,a,b,c,d,e,f] of themes){
 const dunes=name.includes('dunes'),moon=name.includes('moon')
 let s=`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1920 1080" width="1920" height="1080">
 <defs>
 <linearGradient id="sky" x2="0" y2="1"><stop stop-color="${a}"/><stop offset=".52" stop-color="${b}"/><stop offset=".69" stop-color="${c}"/></linearGradient>
 <radialGradient id="halo"><stop stop-color="${c}" stop-opacity=".85"/><stop offset="1" stop-color="${b}" stop-opacity="0"/></radialGradient>
 <linearGradient id="rock" x2="0" y2="1"><stop stop-color="${d}"/><stop offset="1" stop-color="${e}"/></linearGradient>
 <path id="fir" d="M0 0 l-5 17 3 -2 -7 16 4 -2 -8 16 11 -3 v8 h4 v-8 l11 3 -8 -16 4 2 -7 -16 3 2Z"/>
 </defs><rect width="1920" height="1080" fill="url(#sky)"/>
 <circle cx="${1920*f}" cy="470" r="690" fill="url(#halo)"/>`
 for(let i=0;i<470;i++)s+=`<circle cx="${~~(rand()*1920)}" cy="${~~(rand()*430)}" r="${(rand()*1.6).toFixed(1)}" fill="white" opacity="${(rand()*.85).toFixed(2)}"/>`
 s+=`<circle cx="${1920*f}" cy="445" r="${moon?185:94}" fill="#fff4dd"/>`
 if(moon)s+=`<ellipse cx="${1920*f}" cy="445" rx="390" ry="54" transform="rotate(-17 ${1920*f} 445)" fill="none" stroke="#ffece9" stroke-width="18" opacity=".55"/>`
 for(let i=0;i<68;i++)s+=`<ellipse cx="${~~(rand()*1920)}" cy="${~~(rand()*290+340)}" rx="${~~(rand()*340)}" ry="${~~(rand()*8)}" fill="${c}" opacity=".14"/>`
 for(let j=0;j<8;j++){
 let phi=rand()*7,h=0,line='',trees=''
 for(let x=-20;x<1950;x+=4){
 h=h*.95+(rand()-.5)*14
 let y=~~(500+j*74+Math.sin(x/290+phi)*89+(dunes?0:Math.sin(x/87+phi*4)*42+h)-Math.abs(x-1100)*.115)
 line+=x+','+y+' '
 if(!dunes && j>=4 && rand()>.42)trees+=`<use href="#fir" transform="translate(${x} ${y+10}) scale(${(.12+rand()*(j-3)*.38).toFixed(2)}) translate(0 -48)"/>`
 }
 s+=`<g fill="${j>5?e:'url(#rock)'}" opacity="${.25+j*.106}"><polygon points="${line} 1950,1120 -20,1120"/>${trees}</g>`
 }
 writeFileSync('src/View/Collection/'+name+'.svg',s+'</svg>')
}
