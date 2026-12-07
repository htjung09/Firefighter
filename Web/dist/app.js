import {Drill,equipment,scenarios,safety} from "./drill.js";
import {Scene,add,sub,scale,length,panelBounds,fireCenter,pinCenter,zoneCenters,intersect,
  xrTarget,makeAnchor,localPoint,localDirection} from "./scene.js";

const $ = id => document.getElementById(id);
const viewport = $("viewport");
const canvas = $("view");
const controls = $("controls");
const enter = $("xr-enter");
const xrStatus = $("xr-status");
const areaNames = ["왼쪽", "가운데", "오른쪽"];
const state = {
  scene:null, session:null, layer:null, space:null, floor:false, anchor:null, xrMenu:false,
  panelDirty:true, hover:null, time:0, timerStarted:false,
  heldPointer:null, aim:-1, firing:false, projectile:null, raf:null, lastClock:null,
  gripArmed:false, pinStart:null, lastRight:null, velocity:[0,0,0], trigger:false,
  leftGrip:false, triggerCaptured:false, sources:new Map(), xrAvailable:false, xrStarting:false,
  rack:null, carrying:false, nozzleHeld:false, pinTravel:0, coverOpen:false, coverStart:null, impact:null, meterMark:"",
};
const panel=document.createElement("canvas");
panel.width=980;panel.height=850;
const ctx=panel.getContext("2d");
let panels=[];
let drill=new Drill();

const esc=s=>String(s).replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"})[c]);
const clockText = () => {
  const sec=drill.seconds;
  return Math.floor(sec/60)+":"+String(sec%60).padStart(2,"0");
};
const actButton=(label,action,cls="secondary",more="")=>
  '<button class="button '+cls+'" type="button" data-action="'+action+'" '+more+'>'+esc(label)+'</button>';
const card=(label,sub,action,style="",cls="")=>
  '<button class="card '+cls+'" type="button" data-action="'+action+'" style="'+style+'"><strong>'+esc(label)+
  '</strong><small>'+esc(sub)+'</small></button>';

function useHint(inXR=false) {
  if(drill.needsHeatOff) return inXR ?
    "안전하게 닿는 왼쪽 열원 스위치에 오른손을 가져가 트리거를 누르세요." :
    "이 훈련에서는 먼저 안전하게 닿는 스위치로 열원을 끕니다.";
  if(drill.tool==="bottle") return inXR ? (state.gripArmed
    ?"불 아래의 표시된 받침을 향해 손목을 짧게 움직이며 오른손 그립을 놓으세요."
    :state.coverOpen
      ?"그립을 놓은 뒤 보관함 속 용기 가까이에서 다시 눌러 꺼내세요."
      :"오른손을 보관함 뚜껑에 대고 그립을 누른 채 위로 들어 올리세요.")
    : "아래 목표 버튼을 누르고 있다가 놓아 투척하세요.";
  if(inXR && !state.carrying) return "오른손을 소화기 손잡이에 대고 그립을 잡으세요.";
  if(!drill.pinOut) return inXR ? (state.pinStart
    ?"오른손은 고정하고, 왼손 그립으로 잡은 노란 핀을 옆으로 당기세요."
    :"왼손을 노란 핀 가까이에 대고 그립을 누르세요.")
    : "소화기를 작동하려면 먼저 안전핀을 뽑으세요.";
  if(inXR && !state.nozzleHeld) return drill.tool==="co2" ?
    "혼 앞부분은 차가워져요. 왼손으로 청록색 지정 손잡이를 잡으세요." :
    "왼손을 청록색 노즐 손잡이에 대고 그립을 잡으세요.";
  const target=drill.tool==="wet" ? "기름 표면" : "불꽃 아래";
  return inXR ? "왼손 노즐을 "+target+"에 향하고 오른손 트리거로 레버를 눌러 고르게 분사하세요." :
    target+" 또는 목표 버튼을 길게 눌러 세 구역에 고르게 분사하세요.";
}

function mount() {
  try { state.scene=new Scene(canvas); }
  catch(e) {
    $("world-fallback").hidden=false;
    console.info("Firefighter 데스크톱 간편 보기",e.message);
  }
  drill.onChange=render;
  render();
  state.raf=requestAnimationFrame(desktopFrame);
  detect();
  navigator.xr?.addEventListener?.("devicechange",detect);
}

function render() {
  const s=drill.scenario;
  state.panelDirty=true;
  viewport.style.setProperty("--scenario-ink",s.ink);
  $("stage-id").textContent=s.title;
  $("stage-title").textContent=s.incident;
  $("lessons").innerHTML=scenarios.map((place,i)=>
    '<button class="lesson'+(i===drill.id&&drill.page!=="records"?" active":"")+'" data-action="stage-'+i+
    '" type="button" style="--lesson-ink:'+place.ink+'" '+(i===drill.id?'aria-current="true"':'')+
    '><span class="lesson-icon" aria-hidden="true">'+(place.throwOnly?"↗":place.type)+'</span><span><span class="lesson-name">'+
    esc(place.title)+'</span><span class="lesson-desc">'+esc(place.incident)+'</span></span>'+
    (drill.records[i]?.kind==="success"?'<span class="completed" aria-label="완료">✓</span>':"")+'</button>').join("");

  const stages=["observe","tools","operate","result"], step=stages.indexOf(drill.page);
  document.querySelectorAll(".step-track span").forEach((e,i)=>{
    e.className=i===step?"current":i<step?"done":"";
  });

  let content,tip;
  if(drill.page==="observe"){
    tip="불 주변 단서를 살펴보세요.";
    content='<div class="control-heading"><h2>현장 단서 찾기</h2>'+actButton("대피하기","exit","quiet danger")+'</div>'+
      '<div class="grid">'+s.facts.map((fact,i)=>card(drill.seen[i]?"확인한 단서 "+(i+1):"단서 "+(i+1),
        drill.seen[i]?fact:"눌러서 현장 정보를 확인하세요.","clue-"+i,"",drill.seen[i]?"revealed":"")).join("")+'</div>'+
      '<div class="actions">'+actButton("소화용구 고르기","tools","primary",drill.seen.includes(false)?"disabled":"")+'</div>';
  } else if(drill.page==="tools"){
    tip="소화용구 라벨의 적응 화재를 살펴보세요.";
    content='<div class="control-heading"><h2>소화용구 선택</h2>'+actButton("대피하기","exit","quiet danger")+'</div>'+
      '<div class="grid">'+drill.visibleTools.map(key=>card(equipment[key].name,equipment[key].label,"tool-"+key,
        "--card-ink:"+equipment[key].ink)).join("")+'</div>';
  } else if(drill.page==="operate"){
    const e=equipment[drill.tool];
    tip=useHint();
    const use=drill.tool==="bottle" || drill.pinOut;
    content='<div class="control-heading"><h2>'+esc(e.name)+'</h2>'+actButton("대피하기","exit","quiet danger")+'</div>'+
      '<p>'+esc(tip)+'</p>'+
      (use?'<div class="spray-areas" aria-label="조준 구역">'+areaNames.map((area,i)=>
        '<button type="button" class="button secondary spray" data-zone="'+i+'"><i></i><span>'+area+'</span></button>').join("")+'</div>'
        :'<div class="actions">'+(drill.needsHeatOff ? actButton("열원 차단","heat-off","primary") :
          actButton("안전핀 뽑기","pin","primary"))+'</div>')+
      (drill.tool==="bottle"?"":'<div class="supply" aria-label="남은 약제"><span></span></div>')+
      '<div class="equipment-help"><strong>사용법</strong> · '+esc(e.procedure)+'</div>'+
      '<div class="equipment-help"><strong>소화 원리</strong> · '+esc(e.principle)+'</div>'+
      '<div class="actions">'+actButton("다른 용구 고르기","change","quiet")+'</div>';
  } else if(drill.page==="result"){
    const r=drill.result;
    tip=r.kind==="success"?"진화 완료":"다시 연습하거나 다른 훈련을 선택하세요.";
    content='<h2 class="status-title" style="--result-ink:'+r.ink+'">'+esc(r.title)+'</h2><p>'+esc(r.detail)+'</p>'+
      '<div class="equipment-help"><strong>소화 원리</strong> · '+esc(equipment[r.key].principle)+'</div>'+
      '<div class="actions">'+actButton("다시 연습","retry","primary")+actButton("다음 훈련","next")+
      actButton("훈련 기록","records","quiet")+'</div>';
  }else{
    tip="각 현장의 진화 여부를 확인하세요.";
    content='<h2>훈련 기록</h2><ul class="result-list">'+scenarios.map((s,i)=>
      '<li><strong>'+esc(s.title)+'</strong><span>'+esc(drill.records[i]?.title??"아직 연습 전")+'</span></li>').join("")+
      '</ul><div class="actions">'+actButton("훈련으로 돌아가기","retry","primary")+'</div>';
  }
  $("view-tip").textContent=tip;
  controls.innerHTML=content;
  if(state.xrMenu) $("announcer").textContent="훈련 장소 선택";
  else $("announcer").textContent=controls.querySelector("h2")?.textContent??"";
  updateMeters();
}

function updateMeters() {
  const time=clockText();
  if(time!==state.lastClock){
    $("timer").textContent=time;
    $("timer").parentNode.classList.toggle("urgent",drill.remaining<16);
    state.lastClock=time;
    state.panelDirty=true;
  }
  const bar=controls.querySelector(".supply span");
  if (bar) bar.style.width=100*drill.agent/16+"%";
  controls.querySelectorAll(".spray i").forEach((fill,i)=>fill.style.width=drill.zones[i]*100+"%");
}

function resetAction() {
  state.firing=false;
  state.heldPointer=null;
  state.aim=-1;
  state.projectile=null;
  state.gripArmed=false;
  state.pinStart=null;
  state.pinTravel=0;
  state.carrying=false;
  state.nozzleHeld=false;
  state.coverOpen=false;
  state.coverStart=null;
  state.impact=null;
  state.meterMark="";
}

function action(id){
  if(!id) return;
  if (/^stage-[0-3]$/.test(id)){
    resetAction();state.timerStarted=false;state.xrMenu=false;drill.begin(Number(id.at(-1)));
  }else if(id.startsWith("clue-")){
    if(!state.session) state.timerStarted=true;
    drill.reveal(Number(id.at(-1)));
  }else if(id==="tools") drill.openTools();
  else if(id.startsWith("tool-")) {resetAction();drill.collect(id.slice(5));}
  else if(id==="exit") {resetAction();drill.evacuate();}
  else if(id==="change") {resetAction();drill.changeTool();}
  else if(id==="heat-off" && !state.session) drill.cutHeat();
  else if(id==="pin" && !state.session) drill.pullPin();
  else if(id==="retry") action("stage-"+drill.id);
  else if(id==="next") action("stage-"+((drill.id+1)%scenarios.length));
  else if(id==="records") {resetAction();state.xrMenu=false;drill.showRecords();}
  else if(id==="menu") {resetAction();state.xrMenu=true;state.panelDirty=true;}
  else if(id==="recenter") {state.anchor=null;state.panelDirty=true;}
  else if(id==="close-xr") state.session?.end().catch(()=>{});
}

document.querySelector("main").addEventListener("click",e=>{
  const button=e.target.closest("[data-action]");
  if(!button) return;
  const wasControl=controls.contains(button);
  action(button.dataset.action);
  const next=controls.querySelector("h2");
  if(wasControl && next){next.tabIndex=-1;next.focus({preventScroll:true});}
});
$("records").addEventListener("click",()=>action("records"));

function canUse() { return drill.page==="operate" && (drill.pinOut || drill.tool==="bottle"); }
function setPointer(e,zone){
  if(!canUse() || state.projectile) return;
  state.heldPointer=e.pointerId;
  state.firing=drill.tool!=="bottle";
  state.aim=zone;
  e.currentTarget.setPointerCapture?.(e.pointerId);
}
controls.addEventListener("pointerdown",e=>{
  const b=e.target.closest("[data-zone]");
  if (!b || e.button!==0) return;
  setPointer(e,Number(b.dataset.zone));
});
canvas.addEventListener("pointerdown",e=>{
  if(e.button!==0 || !state.scene) return;
  if(drill.page==="observe"){
    const hint=state.scene.pick(e.clientX,e.clientY,state.scene.clues(drill.scenario),44);
    if(hint>=0) action("clue-"+hint);
    return;
  }
  setPointer(e,state.scene.pick(e.clientX,e.clientY,zoneCenters(drill.scenario),33));
});
canvas.addEventListener("pointermove",e=>{
  if(!state.scene || !canUse()) return;
  state.aim=state.scene.pick(e.clientX,e.clientY,zoneCenters(drill.scenario),33);
});

function releasePointer(e){
  if(e.pointerId!==state.heldPointer) return;
  const target=e.target.closest?.("[data-zone]");
  if(!target && e.target===canvas && state.scene) state.aim=state.scene.pick(e.clientX,e.clientY,zoneCenters(drill.scenario),33);
  if(e.type==="pointerup" && drill.tool==="bottle" && canUse()){
    const hitZone=state.aim;
    const start=[.39,1.21,-1.0];
    const end=hitZone>=0?zoneCenters(drill.scenario)[hitZone]:[1.55,.92,-2.43];
    prepareThrow(start,end,.48,hitZone>=0);
  }
  state.heldPointer=null;
  state.firing=false;
}
window.addEventListener("pointerup",releasePointer);
window.addEventListener("pointercancel",releasePointer);
window.addEventListener("blur",()=>{state.firing=false;state.heldPointer=null;});
window.addEventListener("keydown",e=>{
  if(state.session) return;
  if(e.code==="KeyP" && drill.page==="operate") action("pin");
  if(e.code==="Escape" && drill.page!=="result") action("exit");
  if(!/^Digit[123]$/.test(e.code) || e.repeat || !canUse()) return;
  state.aim=Number(e.code.slice(-1))-1;
  state.firing=drill.tool!=="bottle";
  state.keyHeld=e.code;
});
window.addEventListener("keyup",e=>{
  if(state.session || state.keyHeld!==e.code) return;
  if(drill.tool==="bottle" && canUse()){
    const start=[.39,1.21,-1.0],end=zoneCenters(drill.scenario)[state.aim];
    if(end) prepareThrow(start,end,.48,true);
  }
  state.firing=false;
  state.keyHeld=null;
});
controls.addEventListener("click",e=>{
  const b=e.target.closest("[data-zone]");
  if(!b || e.detail!==0 || !canUse()) return;
  const zone=Number(b.dataset.zone);
  if(drill.tool==="bottle") prepareThrow([.39,1.21,-1.0],zoneCenters(drill.scenario)[zone],.48,true);
  else drill.tick(drill.tool==="wet"?1.34:1.12,zone,true);
});

function prepareThrow(start,end,flight,forced) {
  if(state.projectile) return;
  state.projectile={p:start,v:add(scale(sub(end,start),1/flight),[0,9.81*flight*.5,0]),life:0,forced,flight};
}
function stepThrow(dt){
  if(state.impact){
    state.impact.age+=dt;
    if(state.impact.age>.9) state.impact=null;
  }
  const shot=state.projectile;
  if(!shot) return;
  const prev=shot.p;
  shot.life+=dt;
  shot.p=add(add(shot.p,scale(shot.v,dt)),[0,-4.905*dt*dt,0]);
  shot.v=add(shot.v,[0,-9.81*dt,0]);
  if(shot.forced!==undefined){
    if(shot.life>=shot.flight){state.projectile=null;drill.bottleHit(shot.forced);}
    return;
  }
  const target=throwTarget();
  const fall=prev[1]-shot.p[1];
  const landing=fall>0 && prev[1]>=target[1] && shot.p[1]<=target[1] ?
    add(prev,scale(sub(shot.p,prev),(prev[1]-target[1])/fall)) : null;
  const hit=landing && Math.abs(landing[0]-target[0])<=.31 && Math.abs(landing[2]-target[2])<=.215;
  if(hit || shot.p[1]<.05 || shot.life>1.8){
    if(hit) state.impact={point:landing,age:0};
    state.projectile=null;
    drill.bottleHit(!!hit);
  }
}

function throwTarget() { return add(fireCenter(drill.scenario),[0,-.083,.14]); }

function delta(t){
  const dt=state.time?Math.min(.075,Math.max(0,(t-state.time)/1000)):0;
  state.time=t;
  return dt;
}
function desktopFrame(t){
  if(state.session)return;
  const dt=delta(t);
  if(!document.hidden && state.timerStarted){
    drill.tick(dt,state.aim,state.firing);
    stepThrow(dt);
    updateMeters();
  }
  const aiming=state.firing&&drill.page==="operate"&&state.aim>=0;
  const end=zoneCenters(drill.scenario)[state.aim];
  const stream=aiming?[[1.11,.79,-1.89],end]:null;
  state.scene?.desktop(drill,t/1000,state.aim,stream,state.projectile?.p);
  state.raf=requestAnimationFrame(desktopFrame);
}

function status(text,ready=false){
  xrStatus.textContent=text;
  enter.title=text;
  xrStatus.parentNode.classList.toggle("ready",ready);
}
async function detect(){
  if(state.session || state.xrStarting) return;
  if(!state.scene){status("WebGL을 사용할 수 없어 화면 연습만 가능해요"); return;}
  if(!window.isSecureContext){status("Quest AR에는 HTTPS가 필요해요"); return;}
  if(!navigator.xr){status("Quest의 기본 브라우저에서 이 주소를 열면 AR을 확인할 수 있어요"); return;}
  try{
    const available=await navigator.xr.isSessionSupported("immersive-ar");
    if(state.session || state.xrStarting) return;
    state.xrAvailable=available;
    status(available?"Quest AR 사용 가능":"이 브라우저에서 AR이 감지되지 않았어요",available);
    enter.disabled=!available;
  }catch{status("브라우저의 AR 지원 여부를 확인하지 못했어요");}
}

enter.addEventListener("click",async()=>{
  if(!state.scene || state.session || !state.xrAvailable)return;
  state.xrStarting=true;
  enter.disabled=true;
  let session;
  try{
    session=await navigator.xr.requestSession("immersive-ar",{optionalFeatures:["local-floor"]});
    const gl=state.scene.gl;
    await gl.makeXRCompatible();
    const layer=new XRWebGLLayer(session,gl,{alpha:true,antialias:true,framebufferScaleFactor:1});
    session.updateRenderState({baseLayer:layer,depthNear:.04,depthFar:20});
    let floor=true,space;
    try{space=await session.requestReferenceSpace("local-floor");}
    catch{floor=false;space=await session.requestReferenceSpace("local");}
    if(state.raf!==null)cancelAnimationFrame(state.raf);
    Object.assign(state,{session,layer,space,floor,anchor:null,time:0,xrMenu:true,panelDirty:true,
      trigger:false,leftGrip:false,triggerCaptured:false,lastRight:null,velocity:[0,0,0]});
    state.sources.clear();
    resetAction();
    for(const event of ["selectstart","selectend","squeezestart","squeezeend"]){
      session.addEventListener(event,e=>{
        const flags=state.sources.get(e.inputSource)??{trigger:false,grip:false};
        flags[event.startsWith("select")?"trigger":"grip"]=event.endsWith("start");
        state.sources.set(e.inputSource,flags);
      });
    }
    session.addEventListener("end",()=>{
      Object.assign(state,{session:null,layer:null,anchor:null,time:0,xrMenu:false,panelDirty:true});
      resetAction();
      enter.disabled=!state.xrAvailable;
      status("Quest AR 사용 가능",true);
      state.raf=requestAnimationFrame(desktopFrame);
    },{once:true});
    session.requestAnimationFrame(xrFrame);
  } catch(e){
    if(session) await session.end().catch(()=>{});
    status("Quest AR을 시작하지 못했어요");
    enter.disabled=!state.xrAvailable;
    console.warn("Firefighter WebXR 시작 실패",e);
  }finally{state.xrStarting=false;}
});

function tracked(frame,side){
  const source=[...state.session.inputSources].find(s=>s.handedness===side);
  if(!source) return null;
  const tip=frame.getPose(source.targetRaySpace,state.space);
  const grip=frame.getPose(source.gripSpace??source.targetRaySpace,state.space);
  if(!tip || !grip)return null;
  const m=tip.transform.matrix, hand=grip.transform.matrix;
  const point=localPoint([hand[12],hand[13],hand[14]],state.anchor);
  const origin=localPoint([m[12],m[13],m[14]],state.anchor);
  const ray=localDirection([-m[8],-m[9],-m[10]],state.anchor);
  const basis=[...localDirection([hand[0],hand[1],hand[2]],state.anchor),0,
    ...localDirection([hand[4],hand[5],hand[6]],state.anchor),0,
    ...localDirection([hand[8],hand[9],hand[10]],state.anchor),0,
    0,0,0,1];
  const flags=state.sources.get(source);
  const b=source.gamepad?.buttons;
  return {point,origin,ray,basis,trigger:!!(flags?.trigger||b?.[0]?.value>.72),
    grip:!!(flags?.grip||b?.[1]?.value>.70)};
}

function panelHit(ray){
  const q=intersect(ray.origin,ray.ray,panelBounds.z);
  if(!q)return null;
  const b=panelBounds,x=(q[0]-b.x)/b.w+.5,y=.5-(q[1]-b.y)/b.h;
  if(x<0||x>1||y<0||y>1)return null;
  const a=panels.find(r=>x*panel.width>=r.x&&x*panel.width<=r.x+r.w&&y*panel.height>=r.y&&y*panel.height<=r.y+r.h);
  return {q,id:a?.id??null};
}

function toolPart(point,basis,[x,y,z]){
  if(!basis) return add(point,[x,y,z]);
  return add(point,add(add(scale(basis.slice(0,3),x),scale(basis.slice(4,7),y)),scale(basis.slice(8,11),z)));
}

function nearHand(hand,point){
  return !!hand && length(sub(hand.point,point))<.144;
}

function grabState(key,next){
  if(state[key]!==next){state[key]=next;state.panelDirty=true;}
}

function handleBottle(right,previousGrip){
  if(state.projectile) return;
  if(!state.coverOpen){
    const lid=add(state.rack,[0,.108,0]);
    if(right.grip&&!previousGrip&&nearHand(right,lid)) state.coverStart=right.point;
    if(!right.grip) state.coverStart=null;
    if(state.coverStart&&right.point[1]-state.coverStart[1]>.072){
      grabState("coverOpen",true);
      state.coverStart=null;
    }
    return;
  }
  if(right.grip&&!previousGrip&&nearHand(right,state.rack)) grabState("gripArmed",true);
  if(!state.gripArmed||right.grip||!previousGrip) return;
  const speed=length(state.velocity);
  if(speed>=.55){
    state.projectile={p:right.point,life:0,v:scale(state.velocity,1.4*Math.min(1,5.12/speed))};
    state.timerStarted=true;
  }
  grabState("gripArmed",false);
}

function nozzleDock(point,basis){return toolPart(point,basis,[-.126,-.045,-.073]);}

function handleExtinguisher(right,left,previousGrip){
  grabState("carrying",right.grip&&(state.carrying||(!previousGrip&&nearHand(right,state.rack))));
  if(!state.carrying||!left?.grip){
    grabState("pinStart",null);
    grabState("nozzleHeld",false);
    state.pinTravel=0;
    return;
  }
  if(drill.pinOut){
    if(!state.leftGrip&&nearHand(left,nozzleDock(right.point,right.basis))) grabState("nozzleHeld",true);
    return;
  }
  const pin=pinCenter(right.point,right.basis);
  const axis=right.basis.slice(0,3);
  const offset=sub(left.point,pin).reduce((sum,v,i)=>sum-v*axis[i],0);
  if(!state.leftGrip&&nearHand(left,pin)) grabState("pinStart",{offset});
  if(!state.pinStart) return;
  state.pinTravel=Math.max(0,offset-state.pinStart.offset);
  if(state.pinTravel>=.067){
    drill.pullPin();
    grabState("pinStart",null);
    state.pinTravel=0;
  }
}

function xrFrame(t,frame){
  const session=frame.session;
  if(session!==state.session)return;
  session.requestAnimationFrame(xrFrame);
  const pose=frame.getViewerPose(state.space);
  if(!pose)return;
  const dt=delta(t);
  if(!state.anchor){
    state.anchor=makeAnchor(pose.transform.matrix,state.floor);
    const head=localPoint([pose.transform.matrix[12],pose.transform.matrix[13],pose.transform.matrix[14]],state.anchor);
    state.rack=[.245,Math.min(1.20,Math.max(.55,head[1]-.46)),-.50];
  }
  const right=tracked(frame,"right"),left=tracked(frame,"left");
  if(right&&state.lastRight&&dt>0){
    const speed=scale(sub(right.point,state.lastRight.point),1/dt);
    state.velocity=add(scale(state.velocity,.56),scale(speed,.44));
  }else state.velocity=[0,0,0];

  const hit=right&&panelHit(right);
  if(state.hover!==(hit?.id??null)){state.hover=hit?.id??null;state.panelDirty=true;}
  const trigger=right?.trigger??false;
  if(!trigger)state.triggerCaptured=false;
  const heatSwitch=add(state.rack,[-.49,.015,.01]);
  if(trigger&&!state.trigger){
    if(!state.xrMenu && drill.page==="operate" && drill.needsHeatOff && nearHand(right,heatSwitch)){
      state.triggerCaptured=true;
      drill.cutHeat();
    }else if(hit && hit.id && !(state.carrying&&state.nozzleHeld)){
      state.triggerCaptured=true;
      action(hit.id);
    }else if(right && !state.xrMenu && drill.page==="observe"){
      const items=state.scene.clues(drill.scenario);
      const clue=items.findIndex(p=>{
        const q=intersect(right.origin,right.ray,p[2]);
        return q&&length(sub(q,p))<.092;
      });
      if(clue>=0)action("clue-"+clue);
    }
  }
  state.trigger=trigger;
  if(!state.anchor)return;

  let aim=-1,stream=null,nozzle=null;
  let ray=right?[right.origin,hit?.q??add(right.origin,scale(right.ray,2.5))]:null;
  const operating=!state.xrMenu&&drill.page==="operate";
  const previousGrip=state.lastRight?.grip??false;
  if(operating&&right){
    if(drill.tool==="bottle") handleBottle(right,previousGrip);
    else if(!drill.needsHeatOff) handleExtinguisher(right,left,previousGrip);
  }else if(!right){
    grabState("carrying",false);
    grabState("nozzleHeld",false);
    grabState("pinStart",null);
    grabState("gripArmed",false);
    state.pinTravel=0;
    state.coverStart=null;
  }

  const held=operating&&right&&(state.carrying||state.gripArmed)?right.point:state.rack;
  const grip=operating&&right&&(state.carrying||state.gripArmed)?right.basis:null;
  if(operating&&drill.tool!=="bottle"){
    const using=state.carrying&&state.nozzleHeld&&drill.pinOut&&left;
    const direction=using?left.ray:[0,0,-1];
    const point=using?left.point:nozzleDock(held,grip);
    const nozzleLength=drill.tool==="wet"?.183:drill.tool==="co2"?.151:.115;
    const tip=add(point,scale(direction,nozzleLength));
    nozzle={point,tip,connection:toolPart(held,grip,[0,.038,-.073])};
    if(using){
      aim=xrTarget(tip,direction,drill.scenario);
      const end=intersect(tip,direction,fireCenter(drill.scenario)[2])??add(tip,scale(direction,2));
      const firing=trigger&&!state.triggerCaptured;
      ray=firing?null:[tip,end];
      if(firing){stream=[tip,end];state.timerStarted=true;}
    }
  }
  state.leftGrip=left?.grip??false;
  state.lastRight=right;
  if(!state.xrMenu&&state.timerStarted){
    drill.tick(dt,aim,!!stream);
    stepThrow(dt);
    const meterMark=Math.floor(drill.agent*4)+":"+drill.zones.map(v=>Math.floor(v*4)).join("");
    if(state.meterMark!==meterMark){state.meterMark=meterMark;state.panelDirty=true;}
    updateMeters();
  }
  if(state.panelDirty) drawPanel();
  state.scene.immersive(pose,state.layer,state.anchor,drill,t/1000,{
    aim,ray,stream,left:operating?left?.point:null,held:operating?held:null,
    grip:grip??undefined,projectile:state.projectile?.p, nozzle, pinTravel:state.pinTravel,
    lever:!!stream,impact:state.impact,
    rack:operating?state.rack:null, heatSwitch:operating&&drill.tool==="wet"?heatSwitch:null,
    bottle:operating&&drill.tool==="bottle"?{
      opened:state.coverOpen,held:state.gripArmed,lid:state.coverStart?right?.point:null,target:throwTarget()
    }:null
  });
}

function paragraph(text,x,y,width,lineHeight,max=6){
  let line="",lines=[];
  for(const c of text){
    if(c==="\n"||ctx.measureText(line+c).width>width){
      lines.push(line.trim());line=c==="\n"?"":c;
    }else line+=c;
  }
  if(line)lines.push(line.trim());
  lines.slice(0,max).forEach((l,i)=>ctx.fillText(l,x,y+i*lineHeight));
}

function drawPanel(){
  state.panelDirty=false;
  panels=[];
  const x=56,w=868,s=drill.scenario;
  ctx.fillStyle="#101e2b";ctx.fillRect(0,0,panel.width,panel.height);
  ctx.fillStyle=s.ink;ctx.fillRect(0,0,9,panel.height);
  ctx.strokeStyle="#405464";ctx.lineWidth=4;ctx.strokeRect(2,2,panel.width-4,panel.height-4);
  ctx.textBaseline="top";
  const line=(text,y,size=31,ink="#d3e3ec",max=4)=>{
    ctx.fillStyle=ink;ctx.font="600 "+size+"px system-ui";paragraph(text,x,y,w,size*1.39,max);
  };
  const button=(label,id,y,kind="default",left=x,width=w,height=75)=>{
    ctx.fillStyle=state.hover===id?"#40596a":kind==="primary"?"#9f572c":kind==="danger"?"#582f35":"#22384b";
    ctx.fillRect(left,y,width,height);
    ctx.strokeStyle=state.hover===id?"#9de0c9":"#3a556b";ctx.lineWidth=2;ctx.strokeRect(left,y,width,height);
    ctx.fillStyle="#f2f6f8";ctx.font="740 31px system-ui";paragraph(label,left+17,y+17,width-32,36,2);
    panels.push({id,x:left,y,w:width,h:height});
  };
  line("FIREFIGHTER   ·   "+(state.xrMenu?"학교 화재 대응":s.title+"    "+clockText()),45,31,s.ink,1);
  ctx.fillStyle="#354959";ctx.fillRect(x,151,w,2);

  if(state.xrMenu){
    line("훈련 장소 선택",94,45,"#f0f6fa",1);
    line("트리거로 선택하세요. 손목 스트랩을 차고 제자리에서 연습합니다.",177,32);
    scenarios.forEach((level,i)=>button(level.title+"  ·  "+level.incident,"stage-"+i,270+i*85,i===3?"primary":"default"));
    button("훈련 기록","records",645,"default",x,413);
    button("시야 앞에 배치","recenter",645,"default",x+455,413);
    button("AR 나가기","close-xr",738,"danger",x,413);
  }else if(drill.page==="observe"){
    line("단서 살펴보기",94,45,"#f0f6fa",1);
    line(s.incident+"에 불이 났어요. 현장 단서를 확인하세요.",174,32);
    drill.seen.forEach((found,i)=>{
      const y=267+i*146;
      button(found?"✓ 확인한 단서 "+(i+1):"단서 "+(i+1)+" 확인","clue-"+i,y);
      if(found)line(s.facts[i],y+83,26,"#8de3c4",2);
    });
    if(drill.seen.every(Boolean))button("소화용구 고르기","tools",614,"primary");
    button("대피하기","exit",738,"danger",x,413);
    button("훈련 선택","menu",738,"default",x+455,413);
  }else if(drill.page==="tools"){
    line("용구와 적응 화재 표시",94,45,"#f0f6fa",1);
    line("조사한 단서와 라벨을 맞춰 보세요.",178);
    drill.visibleTools.forEach((id,i)=>button(equipment[id].name+"   "+equipment[id].label,"tool-"+id,258+i*98));
    button("대피하기","exit",738,"danger",x,413);
    button("훈련 선택","menu",738,"default",x+455,413);
  }else if(drill.page==="operate"){
    const tool=equipment[drill.tool];
    line(tool.name,94,45,"#f0f6fa",1);
    line(useHint(true),183,38);
    if(drill.tool!=="bottle"){
      ctx.fillStyle="#2d4657";ctx.fillRect(x,360,w,12);
      ctx.fillStyle=tool.ink;ctx.fillRect(x,360,w*drill.agent/16,12);
      drill.zones.forEach((covered,i)=>{
        ctx.fillStyle="#415466";
        ctx.fillRect(x+i*92,379,77,10);
        ctx.fillStyle="#8de3c4";ctx.fillRect(x+i*92,379,77*covered,10);
      });
    }
    line("소화 원리",393,28,s.ink);
    line(tool.principle,445,32,"#d3e3ec",5);
    button("다른 용구 선택","change",738,"default",x,413);
    button("대피하기","exit",738,"danger",x+455,413);
  }else if(drill.page==="result"){
    const r=drill.result;
    line(r.title,94,45,r.ink,1);
    line(r.detail,177,34,"#d3e3ec",5);
    line("소화 원리",410,28,s.ink);
    line(equipment[r.key].principle,458,32,"#d3e3ec",5);
    button("다시 연습","retry",738,"primary",x,413);
    button("훈련 선택","menu",738,"default",x+455,413);
  }else{
    line("훈련 기록",94,45,"#f0f6fa",1);
    drill.records.forEach((r,i)=>line(scenarios[i].title+" · "+(r?.title??"아직 연습 전"),207+i*111,37,r?.ink??"#d3e3ec",2));
    button("훈련 선택","menu",738,"default");
  }
  state.scene.panelTexture(panel);
}

mount();

