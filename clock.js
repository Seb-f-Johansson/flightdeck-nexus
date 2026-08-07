export function createClock(source='local', simulatorIso=null){return {source,localAnchor:new Date(),simulatorIso:simulatorIso||new Date().toISOString(),offsetMinutes:0,connected:source==='local'}}
export function setClockSource(clock,source,simulatorIso){clock.source=source;if(simulatorIso)clock.simulatorIso=simulatorIso;clock.connected=source==='local'||Boolean(simulatorIso);return clock}
export function advanceClock(clock,minutes){clock.offsetMinutes+=minutes;return clock}
export function clockDate(clock){const base=clock.source==='simulator'?new Date(clock.simulatorIso):new Date();return new Date(base.getTime()+clock.offsetMinutes*60000)}
export function updateSimulatorTime(clock,simulatorIso){clock.simulatorIso=simulatorIso;clock.connected=true;return clock}
export function clockLabel(clock){return new Intl.DateTimeFormat(undefined,{hour:'2-digit',minute:'2-digit',second:'2-digit',hour12:false,...(clock.source==='simulator'?{timeZone:'UTC'}:{})}).format(clockDate(clock))}
