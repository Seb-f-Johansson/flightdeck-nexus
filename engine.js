export const TASKS = [
  ['deboard','Deboarding',12], ['clean','Cabin cleaning',18], ['cater','Catering',24],
  ['fuel','Fuel uplift',27], ['bags','Baggage loading',31], ['board','Passenger boarding',34]
];

export function createFlight(seed = 441) {
  const rnd = mulberry32(seed);
  const passengers = Array.from({length:162}, (_, i) => ({
    id:i+1, name:`Passenger ${i+1}`, group: i < 14 ? 'Connection' : i < 22 ? 'Priority' : 'Local',
    bag:rnd()>.14, boarded:false, connectionRisk:i<14 && rnd()>.55, assistance:rnd()>.96
  }));
  return {
    seed, now: 0, etd: 42, phase:'TURNAROUND', flight:'SK 441', route:'EKCH → EGLL', gate:'B7', aircraft:'A320neo',
    slot:{ctotOffset:40,ctotIso:null,tsatIso:null,tobtIso:null,taxiMinutes:18,lateTolerance:10,doorBuffer:4,gateCloseLead:10,policy:'recommend'},schedule:null,planSource:'Demo plan',atcProvider:'SayIntentions',
    passengers, tasks:Object.fromEntries(TASKS.map(([id,label,duration]) => [id,{id,label,duration,progress:0,state:'waiting'}])),
    events:[], decisions:[], audit:[], cost:0, bagsLoaded:0, fuelKg:0, targetFuelKg:7400, payloadLimited:true
  };
}

export function setOperationalTimes(state,{provider,tobtIso=null,tsatIso=null,ctotIso=null},timeLabel='--:--'){
  state.atcProvider=provider||state.atcProvider;
  state.slot.tobtIso=tobtIso;state.slot.tsatIso=tsatIso;state.slot.ctotIso=ctotIso;
  state.audit.unshift({time:timeLabel,service:'Operational times',status:'updated manually',source:state.atcProvider});
  return state;
}

export function slotStatus(state,currentIso=null){
  const s=state.slot,targetOffBlock=s.ctotOffset-s.taxiMinutes,latestOffBlock=s.ctotOffset+s.lateTolerance-s.taxiMinutes,passengerCutoff=latestOffBlock-s.doorBuffer;
  const missing=state.passengers.filter(p=>!p.boarded&&!p.offloaded);
  if(state.schedule&&currentIso){
    const hasCtot=Boolean(s.ctotIso),takeoff=new Date(hasCtot?s.ctotIso:state.schedule.scheduledTakeoff),offBlock=new Date(s.tobtIso||state.schedule.scheduledOut),latest=hasCtot?new Date(takeoff.getTime()+(s.lateTolerance-s.taxiMinutes)*60000):null,gateClose=new Date(offBlock.getTime()-s.gateCloseLead*60000),minutes=Math.floor((gateClose-new Date(currentIso))/60000);
    return {targetOffBlockIso:offBlock.toISOString(),latestOffBlockIso:latest?.toISOString()||null,passengerCutoffIso:gateClose.toISOString(),minutesToCutoff:minutes,missing,atRisk:missing.length>0&&minutes<=10,expired:minutes<=0};
  }
  return {targetOffBlock,latestOffBlock,passengerCutoff,minutesToCutoff:passengerCutoff-state.now,missing,atRisk:missing.length>0&&state.now>=passengerCutoff-10,expired:state.now>=passengerCutoff};
}

export function protectSlot(state,timeLabel='--:--'){
  const slot=slotStatus(state),offloaded=slot.missing;
  offloaded.forEach(p=>p.offloaded=true);
  const removedBags=offloaded.filter(p=>p.bag).length;
  state.pendingBagRemoval=removedBags;
  if(removedBags)state.tasks.bagoffload={id:'bagoffload',label:'No-show baggage removal',duration:0,progress:0,state:'active'};
  state.cost+=offloaded.length*165;
  state.audit.unshift({time:timeLabel,service:'Passenger reconciliation',status:`${offloaded.length} no-show`,source:'Turnaround'});
  state.decisions.push({id:'slot-protection',choice:'offload',passengers:offloaded.length,bags:removedBags});
  return {passengers:offloaded.length,bags:removedBags};
}

export function applyServiceEvent(state,event,timeLabel='--:--'){
  const task=state.tasks[event.service]; if(!task)return false;
  const stateMap={requested:'waiting',active:'active',completed:'complete',failed:'failed'};
  task.state=stateMap[event.status]||task.state;
  if(Number.isFinite(event.progress))task.progress=Math.max(task.progress,event.progress);
  if(event.status==='completed')task.progress=100;
  if(event.service==='board'){
    const available=state.passengers.filter(p=>!p.offloaded);
    const target=Math.round(available.length*task.progress/100);
    available.filter(p=>!p.boarded).slice(0,target-available.filter(p=>p.boarded).length).forEach(p=>p.boarded=true);
  }
  if(event.service==='bags')state.bagsLoaded=Math.round(state.passengers.filter(p=>p.bag&&!p.offloaded).length*task.progress/100);
  if(event.service==='fuel')state.fuelKg=Math.round(state.targetFuelKg*task.progress/100);
  if(event.service==='bagoffload'&&event.status==='completed'){state.bagsLoaded=Math.max(0,state.bagsLoaded-(state.pendingBagRemoval||0));state.pendingBagRemoval=0}
  state.audit.unshift({time:timeLabel,service:task.label,status:event.status,source:event.source||'GSX'});
  return true;
}

export function advance(state, minutes=1, progressServices=true) {
  state.now += minutes;
  for (const task of progressServices?Object.values(state.tasks):[]) {
    if (task.state !== 'active') continue;
    task.progress = Math.min(100, task.progress + minutes/task.duration*100);
    if (task.progress >= 99.999) { task.progress=100; task.state='complete'; }
  }
  const board = state.tasks.board;
  if (progressServices && board.state === 'active') {
    const eligible = state.passengers.filter(p=>!p.boarded && (!p.connectionRisk || state.now>=28));
    eligible.slice(0, Math.ceil(minutes*5)).forEach(p=>p.boarded=true);
  }
  if (progressServices && board.state === 'complete') state.passengers.filter(p=>!p.offloaded).forEach(p=>p.boarded=true);
  if(progressServices){state.bagsLoaded = Math.min(state.passengers.filter(p=>p.bag).length, Math.round((state.tasks.bags.progress/100)*142));state.fuelKg = Math.round((state.tasks.fuel.progress/100)*state.targetFuelKg)}
  triggerEvents(state);
  return state;
}

export function startTask(state,id) {
  const deps={clean:['deboard'],board:['clean'],bags:['deboard']};
  if ((deps[id]||[]).some(d=>state.tasks[d].state!=='complete')) return false;
  if (state.tasks[id].state==='waiting') state.tasks[id].state='active';
  return true;
}

function triggerEvents(s) {
  if(s.now>=14 && !s.events.some(e=>e.id==='slot')) s.events.push({id:'slot',title:'ATC slot delay',detail:'Departure slot moved 18 minutes. Revised target 13:20.',severity:'amber'});
  if(s.now>=26 && !s.events.some(e=>e.id==='connections')) s.events.push({id:'connections',title:'Late connections',detail:'Seven passengers are expected at the gate in six minutes.',severity:'red',decision:true});
  if(s.now>=34 && !s.events.some(e=>e.id==='payload')) s.events.push({id:'payload',title:'Payload restriction',detail:'Current conditions require 420 kg to be removed.',severity:'red',decision:true});
}

export function decide(s,id,choice) {
  if(s.decisions.some(d=>d.id===id)) return s;
  if(id==='connections') {
    if(choice==='wait'){s.etd+=6;s.cost+=350;} else {s.passengers.filter(p=>p.connectionRisk).forEach(p=>p.offloaded=true);s.cost+=2100;}
  }
  if(id==='payload') {
    if(choice==='cargo'){s.cost+=480;s.payloadLimited=false;} else {s.targetFuelKg-=500;s.cost+=120;s.payloadLimited=false;}
  }
  s.decisions.push({id,choice}); return s;
}

export function readiness(s) {
  const blocking=['clean','cater','fuel','bags','board'].filter(id=>s.tasks[id].state!=='complete');
  if(s.payloadLimited) blocking.push('payload decision');
  if((s.pendingBagRemoval||0)>0)blocking.push('no-show baggage removal');
  const boarded=s.passengers.filter(p=>p.boarded&&!p.offloaded).length;
  const total=s.passengers.filter(p=>!p.offloaded).length;
  if(boarded!==total) blocking.push('passenger reconciliation');
  return {ready:!blocking.length,blocking,boarded,total,delay:Math.max(0,s.now-s.etd)};
}

function mulberry32(a){return()=>{let t=a+=0x6D2B79F5;t=Math.imul(t^t>>>15,t|1);t^=t+Math.imul(t^t>>>7,t|61);return((t^t>>>14)>>>0)/4294967296}}
