const identity = new Float32Array([1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]);

export const add = (a,b) => a.map((v,i)=>v+b[i]);
export const sub = (a,b) => a.map((v,i)=>v-b[i]);
export const scale = (a,k) => a.map(v=>v*k);
export const dot = (a,b) => a.reduce((s,v,i)=>s+v*b[i],0);
export const length = a => Math.hypot(...a);
const cross = (a,b) => [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]];
const unit = a => scale(a,1/(length(a)||1));

function mul(a,b) {
  const out = new Float32Array(16);
  for (let i=0;i<4;i++) for (let j=0;j<4;j++)
    out[i*4+j] = a[j]*b[i*4]+a[j+4]*b[i*4+1]+a[j+8]*b[i*4+2]+a[j+12]*b[i*4+3];
  return out;
}

function frame(x,y,z,p) {
  return new Float32Array([...x,0,...y,0,...z,0,...p,1]);
}

function affine(p, size=[1,1,1], yaw=0) {
  const c=Math.cos(yaw), s=Math.sin(yaw);
  return frame([c*size[0],0,-s*size[0]],[0,size[1],0],[s*size[2],0,c*size[2]],p);
}

function desktopCamera(aspect) {
  const eye=[.08,1.54,0], back=unit(sub(eye,[.52,.82,-2.56]));
  const right=unit(cross([0,1,0],back)), up=cross(back,right);
  const view=new Float32Array([
    right[0],up[0],back[0],0,right[1],up[1],back[1],0,right[2],up[2],back[2],0,
    -dot(right,eye),-dot(up,eye),-dot(back,eye),1
  ]);
  const f=1/Math.tan(52*Math.PI/360), n=.025, far=25;
  const projection=new Float32Array([f/aspect,0,0,0,0,f,0,0,0,0,(far+n)/(n-far),-1,0,0,2*far*n/(n-far),0]);
  return mul(projection,view);
}

function indexedGrid(rows, cols, point) {
  const data=[];
  const face=(r,c)=>data.push(...point(r/rows,c/cols));
  for(let r=0;r<rows;r++) for(let c=0;c<cols;c++) {
    face(r,c);face(r+1,c);face(r+1,c+1);face(r,c);face(r+1,c+1);face(r,c+1);
  }
  return data;
}

function cube() {
  const faces=[
    [[1,0,0],[0,0,-1],[0,1,0]], [[-1,0,0],[0,0,1],[0,1,0]],
    [[0,1,0],[1,0,0],[0,0,-1]], [[0,-1,0],[1,0,0],[0,0,1]],
    [[0,0,1],[1,0,0],[0,1,0]], [[0,0,-1],[-1,0,0],[0,1,0]]
  ];
  return faces.flatMap(([n,x,y])=>indexedGrid(1,1,(r,c)=>[
    ...add(add(scale(n,.5),scale(x,c-.5)),scale(y,r-.5)),...n,c,r
  ]));
}

function cylinder() {
  const side=indexedGrid(1,24,(r,c)=>{
    const x=Math.cos(c*Math.PI*2), z=Math.sin(c*Math.PI*2);
    return [x*.5,r-.5,z*.5,x,0,z,c,r];
  });
  for (const h of [-.5,.5]) for (let i=0;i<24;i++) {
    const n=Math.sign(h);
    for(const k of [-1,i,i+1]) {
      const x=k<0?0:Math.cos(k*Math.PI/12)*.5,z=k<0?0:Math.sin(k*Math.PI/12)*.5;
      side.push(x,h,z,0,n,0,x+.5,z+.5);
    }
  }
  return side;
}

function sphere() {
  return indexedGrid(10,16,(r,c)=>{
    const t=r*Math.PI,u=c*Math.PI*2,n=[Math.sin(t)*Math.cos(u),Math.cos(t),Math.sin(t)*Math.sin(u)];
    return [...scale(n,.5),...n,c,r];
  });
}

const quad=indexedGrid(1,1,(r,c)=>[c-.5,r-.5,0,0,0,1,c,r]);
const vs=`
attribute vec3 p; attribute vec3 n; attribute vec2 uv;
uniform mat4 vp; uniform mat4 model;
varying vec3 norm; varying vec2 tex;
void main() { tex=uv; norm=mat3(model)*n; gl_Position=vp*model*vec4(p,1.0); }`;
const fs=`
precision mediump float;
varying vec3 norm; varying vec2 tex;
uniform vec4 color; uniform float textured; uniform float emissive; uniform sampler2D image;
void main() {
  if (textured > 0.5) { gl_FragColor=texture2D(image,tex); return; }
  float light=0.6+0.4*max(0.0,dot(normalize(norm),normalize(vec3(-0.3,1.0,0.8))));
  gl_FragColor=vec4(color.rgb*mix(light,1.0,emissive),color.a);
}`;

function program(gl) {
  function shader(type, code) {
    const object=gl.createShader(type);
    gl.shaderSource(object,code);gl.compileShader(object);
    if (!gl.getShaderParameter(object,gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(object));
    return object;
  }
  const p=gl.createProgram(), a=shader(gl.VERTEX_SHADER,vs), b=shader(gl.FRAGMENT_SHADER,fs);
  gl.attachShader(p,a);gl.attachShader(p,b);gl.linkProgram(p);gl.deleteShader(a);gl.deleteShader(b);
  if (!gl.getProgramParameter(p,gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
  return p;
}

const colours = {
  floor:[.10,.15,.19,1], steel:[.22,.30,.35,1], wood:[.43,.25,.14,1], onyx:[.08,.12,.15,1],
  light:[.78,.81,.80,1], paper:[.87,.81,.65,1], coal:[.30,.18,.12,1],
  red:[.82,.10,.13,1], ring:[1,.69,.18,1], ember:[1,.25,.06,1],
  core:[1,.80,.25,1], teal:[.38,.83,.72,1], blue:[.19,.43,.64,1]
};
const rgb = s => [1,3,5].map(i=>parseInt(s.slice(i,i+2),16)/255).concat(1);
export const panelBounds={x:-.65,y:1.47,z:-2.32,w:1.31,h:1.23};
export const fireCenter = level => [.69, level.type==="C" ? .851 : .91, -2.56];
export const pinCenter = (position,matrix=null) => {
  if (!matrix) return add(position,[-.075,.05,-.038]);
  return add(position,add(add(scale([matrix[0],matrix[1],matrix[2]],-.075),
    scale([matrix[4],matrix[5],matrix[6]],.05)),scale([matrix[8],matrix[9],matrix[10]],-.038)));
};
export const zoneCenters = level => [-.14,0,.14].map(x=>add(fireCenter(level),[x,0,0]));

export function intersect(origin,direction,z) {
  const t=(z-origin[2])/direction[2];
  return Number.isFinite(t) && t>0 ? add(origin,scale(direction,t)) : null;
}

export function xrTarget(origin,direction,level) {
  const point=intersect(origin,direction,fireCenter(level)[2]);
  if (!point) return -1;
  let nearest=-1, distance=.109;
  for (const [i,p] of zoneCenters(level).entries()) {
    const next=length(sub(p,point));
    if (next<distance) { nearest=i; distance=next; }
  }
  return nearest;
}

export function makeAnchor(matrix, floor) {
  const forward=unit([-matrix[8],0,-matrix[10]]);
  const yaw=Math.atan2(-forward[0],-forward[2]);
  const pos=[matrix[12],floor ? 0 : matrix[13]-1.52,matrix[14]];
  return {matrix:affine(pos,[1,1,1],yaw), pos, yaw};
}
export function localPoint(world,a) {
  const [x,y,z]=sub(world,a.pos),c=Math.cos(a.yaw),s=Math.sin(a.yaw);
  return [c*x-s*z,y,s*x+c*z];
}
export function localDirection(d,a) {
  const [x,y,z]=d,c=Math.cos(a.yaw),s=Math.sin(a.yaw);
  return [c*x-s*z,y,s*x+c*z];
}

export class Scene {
  constructor(canvas) {
    const gl=canvas.getContext("webgl",{alpha:true,antialias:true,premultipliedAlpha:false,xrCompatible:true});
    if (!gl) throw new Error("WebGL을 사용할 수 없어요.");
    this.canvas=canvas;this.gl=gl;
    this.program=program(gl);
    this.shader={};
    for(const key of ["p","n","uv"]) this.shader[key]=gl.getAttribLocation(this.program,key);
    for(const key of ["vp","model","color","textured","image","emissive"]) this.shader[key]=gl.getUniformLocation(this.program,key);
    this.shapes={};
    for(const [name,vertices] of Object.entries({box:cube(),round:cylinder(),ball:sphere(),quad})) {
      const buffer=gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER,buffer);gl.bufferData(gl.ARRAY_BUFFER,new Float32Array(vertices),gl.STATIC_DRAW);
      this.shapes[name]={buffer,count:vertices.length/8};
    }
    this.panel=gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D,this.panel);
    for(const f of [gl.TEXTURE_MIN_FILTER,gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D,f,gl.LINEAR);
    for(const f of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D,f,gl.CLAMP_TO_EDGE);
    this.anchor=identity;
    this.updatePerspective();
  }

  updatePerspective() {
    const rect=this.canvas.getBoundingClientRect();
    const d=Math.min(1.6,window.devicePixelRatio||1), w=Math.max(1,Math.round(rect.width*d)), h=Math.max(1,Math.round(rect.height*d));
    if (this.canvas.width!==w || this.canvas.height!==h) {
      this.canvas.width=w;this.canvas.height=h;
    }
    this.desktopPV=desktopCamera(w/h);
  }

  panelTexture(canvas) {
    const gl=this.gl;
    gl.bindTexture(gl.TEXTURE_2D,this.panel);gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);
    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,canvas);
    gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,false);
  }

  draw(shape,model,c,light=0,texture=false) {
    const gl=this.gl,u=this.shader,mesh=this.shapes[shape];
    if (mesh!==this.bound) {
      gl.bindBuffer(gl.ARRAY_BUFFER,mesh.buffer);
      for (const [key,len,off] of [["p",3,0],["n",3,12],["uv",2,24]]) {
        gl.enableVertexAttribArray(u[key]);gl.vertexAttribPointer(u[key],len,gl.FLOAT,false,32,off);
      }
      this.bound=mesh;
    }
    gl.uniformMatrix4fv(u.model,false,mul(this.anchor,model));
    gl.uniform4fv(u.color,c);gl.uniform1f(u.textured,texture?1:0);gl.uniform1f(u.emissive,light);
    gl.drawArrays(gl.TRIANGLES,0,mesh.count);
  }

  item(shape,pos,sizes,color,yaw=0,light=0) { this.draw(shape,affine(pos,sizes,yaw),color,light); }
  box(p,s,c,y=0) { this.item("box",p,s,c,y); }

  beam(a,b,width,c) {
    const dir=sub(b,a),len=length(dir);
    if (!len) return;
    const z=scale(dir,1/len),x=unit(cross(Math.abs(z[1])>.95?[1,0,0]:[0,1,0],z)),y=cross(z,x);
    this.draw("box",frame(scale(x,width),scale(y,width),scale(z,len),scale(add(a,b),.5)),c,1);
  }

  preparation(framebuffer, bg) {
    const gl=this.gl;
    gl.bindFramebuffer(gl.FRAMEBUFFER,framebuffer);
    gl.clearColor(...bg);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
    gl.enable(gl.DEPTH_TEST);gl.depthMask(true);gl.disable(gl.CULL_FACE);
    gl.useProgram(this.program);
    gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,this.panel);gl.uniform1i(this.shader.image,0);
    this.bound=null;
  }

  desktop(drill,t,aim,stream,projectile) {
    this.updatePerspective();
    this.anchor=identity;
    const gl=this.gl;
    this.preparation(null,[.047,.075,.103,1]);
    gl.viewport(0,0,this.canvas.width,this.canvas.height);
    gl.uniformMatrix4fv(this.shader.vp,false,this.desktopPV);
    this.world(drill,t,{aim,stream,projectile,held:drill.page==="operate"?[1.11,.79,-1.79]:null});
  }

  immersive(pose,layer,anchor,drill,t,data) {
    const gl=this.gl;
    this.anchor=anchor.matrix;
    this.preparation(layer.framebuffer,[0,0,0,0]);
    for(const view of pose.views) {
      const v=layer.getViewport(view);
      gl.viewport(v.x,v.y,v.width,v.height);
      gl.uniformMatrix4fv(this.shader.vp,false,mul(view.projectionMatrix,view.transform.inverse.matrix));
      this.world(drill,t,data);
      const p=panelBounds;
      this.draw("quad",affine([p.x,p.y,p.z],[p.w,p.h,1]),colours.light,1,true);
    }
  }

  world(drill,t,data) {
    const scenario=drill.scenario, target=fireCenter(scenario);
    const x=target[0], z=target[2];
    this.box([x,.012,z],[1.12,.048,.87],colours.floor);
    this.box([x,.042,z+.438],[1.12,.009,.012],rgb(scenario.ink));
    const tableY=scenario.type==="C" ? .77 : .75;
    this.box([x,tableY,z],[.96,.047,.53],colours.wood);
    for (const dx of [-.41,.41]) for (const dz of [-.20,.20])
      this.box([x+dx,tableY*.49,z+dz],[.038,tableY-.025,.041],colours.steel);

    if (scenario.type==="C") {
      this.box([x,.821,z+.011],[.54,.053,.095],colours.light);
      for(const dx of [-.20,-.10,0,.10,.20]) this.box([x+dx,.85,z+.016],[.033,.008,.04],colours.onyx);
      this.item("ball",[x+.215,.853,z+.011],[.034,.021,.027],colours.teal,0,1);
      this.box([x,1.012,z-.115],[.51,.296,.061],colours.onyx);
      this.box([x,1.012,z-.079],[.466,.247,.009],colours.blue);
      this.box([x,.838,z-.115],[.047,.105,.052],colours.steel);
      this.box([x,.789,z+.092],[.365,.02,.11],colours.onyx);
      this.beam([x-.15,.824,z+.05],[x-.15,.804,z+.243],.022,colours.onyx);
    } else if (scenario.type==="K") {
      this.box([x,.797,z],[.62,.064,.38],colours.onyx);
      this.item("round",[x,.858,z],[.48,.064,.39],colours.steel);
      this.item("round",[x,.892,z],[.445,.007,.355],drill.result?.kind==="success"?colours.teal:[.66,.39,.10,1]);
      this.box([x+.33,.861,z],[.215,.033,.045],colours.onyx);
    } else {
      this.item("round",[x,.832,z],[.49,.123,.39],colours.steel);
      this.item("round",[x,.896,z],[.504,.019,.41],colours.onyx);
      for(let i=0;i<5;i++) this.box([x-.15+i*.077,.912,z+.03*(i%3)],[.114,.013,.103],colours.paper,i*.34);
    }

    const alive=drill.result?.kind!=="success";
    zoneCenters(scenario).forEach((p,i)=>{
      const covered=drill.zones[i];
      this.item("round",add(p,[0,.005,.115]),[.065,.007,.038],i===data.aim?colours.teal:covered===1?colours.teal:colours.ring,0,1);
      if(drill.tool==="wet"&&covered>0) this.item("round",add(p,[0,-.011,0]),
        [.154*covered,.006,.275*covered],colours.teal,0,1);
      if (!alive) return;
      const f=Math.max(.06,1-covered);
      const bob=.92+.14*Math.sin(t*9+i*1.81);
      this.item("ball",add(p,[0,.096*f,0]),[.105*f,.25*f*bob,.091*f],colours.ember,0,1);
      this.item("ball",add(p,[.012*Math.sin(t*5+i),.059*f,.039]),[.073*f,.141*f,.067*f],colours.core,0,1);
      const spark=(t*.68+i*.29)%1;
      if(covered<1) this.item("ball",add(p,[.035*Math.sin(t*5+i),.13+spark*.24,-.011]),
        [.017*(1-spark)+.009,.026*(1-spark)+.009,.012],colours.ring,0,1);
    });

    if (drill.page==="observe") for (const [i,p] of this.clues(scenario).entries()) {
      this.item("ball",p,[.076,.076,.076],drill.seen[i]?colours.teal:colours.ring,0,1);
      this.item("ball",add(p,[0,0,.039]),[.029,.029,.008],colours.onyx);
    }

    if(data.rack && !data.bottle){
      this.box(add(data.rack,[0,-.213,0]),[.22,.027,.19],colours.steel);
      this.box(add(data.rack,[0,-.23,0]),[.18,.013,.15],colours.ring);
    }
    if(data.heatSwitch){
      this.box(add(data.heatSwitch,[0,0,-.026]),[.151,.13,.071],colours.onyx);
      this.item("ball",data.heatSwitch,[.074,.074,.052],drill.heatOff?colours.teal:colours.ember,0,1);
    }
    if(data.bottle && drill.page==="operate"){
      this.throwCase(data.rack,data.bottle);
      this.box(add(data.bottle.target,[0,-.011,0]),[.62,.022,.43],colours.steel);
      this.box(add(data.bottle.target,[0,.001,.197]),[.58,.003,.022],colours.ring);
      this.box(add(data.bottle.target,[0,.001,-.197]),[.58,.003,.022],colours.ring);
    }
    if(data.held && drill.tool && drill.page==="operate" && !data.projectile && (!data.bottle || data.bottle.opened))
      this.tool(drill.tool,data.held,drill.pinOut,data.grip,data.nozzle,data.pinTravel,data.lever);
    if (data.projectile) this.tool("bottle",data.projectile,true);
    if(data.impact) this.splash(data.impact);
    if (data.left) this.item("ball",data.left,[.049,.049,.049],colours.teal,0,1);
    if (data.stream) {
      const [from,to]=data.stream;
      const wet=drill.tool==="wet", carbon=drill.tool==="co2";
      const tint=wet?colours.teal:carbon?colours.light:colours.paper;
      for(let i=0;i<18;i++) {
        const k=(t*3+i/18)%1, q=add(from,scale(sub(to,from),k));
        const s=wet?.010+k*.009:carbon?.015+k*.031:.013+k*.017;
        this.item("ball",add(q,[.045*Math.sin(i*2+t*9)*k,.03*Math.cos(i*3+t*5)*k,0]),
          [s,s,s],tint,0,1);
      }
    }
    if(data.ray) this.beam(data.ray[0],data.ray[1],.003,colours.teal);
  }

  clues(level) {
    const [x,y,z]=fireCenter(level);
    return [[x-.25,y+.44,z+.07],[x+.25,y+.34,z+.09]];
  }

  throwCase(p,bottle) {
    this.box(add(p,[0,-.091,0]),[.258,.035,.216],colours.onyx);
    for(const x of [-.116,.116]) this.box(add(p,[x,-.029,0]),[.022,.109,.215],colours.steel);
    this.box(add(p,[0,-.039,-.1]),[.217,.089,.02],colours.steel);
    const lid=bottle.lid??add(p,bottle.opened?[0,.028,-.139]:[0,.086,0]);
    this.box(lid,bottle.opened?[.259,.035,.14]:[.259,.031,.218],colours.steel);
    this.box(add(lid,[0,.024,0]),[.09,.034,.039],colours.ring);
  }

  splash({point,age}) {
    for(let i=0;i<16;i++){
      const angle=i*Math.PI/8, radius=age*(.16+i%3*.13);
      const y=Math.max(.008,age*(.8+i%4*.22)-1.7*age*age);
      const position=add(point,[Math.cos(angle)*radius,y,Math.sin(angle)*radius]);
      const size=.021*(1-age)+.005;
      this.item("ball",position,[size,size,size],colours.teal,0,1);
    }
  }

  tool(key,p,pinOut,basis=identity,nozzle=null,pinTravel=0,lever=false) {
    const attach=(local,sizes,color,shape="box",yaw=0)=>{
      const body=frame([basis[0],basis[1],basis[2]],[basis[4],basis[5],basis[6]],[basis[8],basis[9],basis[10]],p);
      this.draw(shape,mul(body,affine(local,sizes,yaw)),color);
    };
    if(key==="bottle"){
      attach([0,0,0],[.089,.14,.087],colours.red,"ball");
      attach([0,.073,0],[.058,.031,.056],colours.steel,"round");
      attach([0,.002,.045],[.059,.041,.008],colours.light);
      return;
    }
    const bodyColour=key==="wet"?colours.light:colours.red;
    attach([0,-.083,0],[.122,.205,.122],bodyColour,"round");
    attach([0,.021,0],[.116,.059,.116],bodyColour,"ball");
    attach([0,-.183,0],[.127,.021,.127],colours.onyx,"round");
    attach([0,-.087,.064],[.088,.083,.008],key==="wet"?colours.teal:colours.light);
    attach([0,.056,0],[.063,.033,.11],colours.steel);
    attach([0,lever?.065:.081,.040],[.045,.018,.12],colours.onyx);
    if(!pinOut){
      attach([-.048-pinTravel,.05,-.038],[.055,.011,.011],colours.ring);
      for(let i=0;i<12;i++){
        const angle=i*Math.PI/6;
        attach([-.075-pinTravel,.05+.021*Math.cos(angle),-.038+.021*Math.sin(angle)],
          [.010,.013,.013],colours.ring,"ball");
      }
    }
    if(!nozzle){
      attach([0,.038,-.082],[key==="co2"?.075:.033,.04,.12],colours.onyx);
      return;
    }
    const tipOffset=sub(nozzle.tip,nozzle.point);
    const hoseTail=sub(nozzle.point,scale(tipOffset,.25));
    const bend=add(scale(add(nozzle.connection,hoseTail),.5),[0,-.044,0]);
    this.beam(nozzle.connection,bend,.013,colours.onyx);
    this.beam(bend,hoseTail,.013,colours.onyx);
    this.beam(hoseTail,add(nozzle.point,scale(tipOffset,.30)),.039,colours.teal);
    const headStart=add(nozzle.point,scale(tipOffset,.30));
    const headMiddle=add(nozzle.point,scale(tipOffset,.70));
    this.beam(headStart,headMiddle,key==="co2"?.042:.018,colours.onyx);
    this.beam(headMiddle,nozzle.tip,key==="co2"?.073:.018,colours.onyx);
  }

  pick(clientX,clientY,points,radius=32) {
    const rect=this.canvas.getBoundingClientRect();
    const m=this.desktopPV;
    if (!m) return -1;
    let best=-1,win=radius;
    for (const [i,[x,y,z]] of points.entries()) {
      const w=m[3]*x+m[7]*y+m[11]*z+m[15];
      const px=(m[0]*x+m[4]*y+m[8]*z+m[12])/w;
      const py=(m[1]*x+m[5]*y+m[9]*z+m[13])/w;
      const d=Math.hypot(clientX-(rect.left+(px+1)*rect.width/2),clientY-(rect.top+(1-py)*rect.height/2));
      if(d<win){best=i;win=d;}
    }
    return best;
  }
}

