// A future SimConnect/WASM bridge reads these. Numeric GSX values are normalized
// in that bridge so the domain engine does not depend on undocumented semantics.
export const GSX_LVARS={deboard:'L:FSDT_GSX_DEBOARDING_STATE',board:'L:FSDT_GSX_BOARDING_STATE',cater:'L:FSDT_GSX_CATERING_STATE',fuel:'L:FSDT_GSX_REFUELING_STATE',departure:'L:FSDT_GSX_DEPARTURE_STATE'};
export const DEMO_SEQUENCE=[['deboard','requested',0],['deboard','active',15],['deboard','completed',100],['cater','requested',0],['fuel','requested',0],['cater','active',25],['fuel','active',20],['cater','completed',100],['fuel','completed',100],['clean','completed',100],['bags','active',30],['board','active',20],['bags','active',75],['board','active',70],['bags','completed',100],['board','completed',100]].map(([service,status,progress])=>({service,status,progress,source:'GSX demo'}));
export function createGsxAdapter(){return {mode:'demo',connected:true,index:0,lastEvent:null}}
export function nextGsxEvent(adapter){const event=DEMO_SEQUENCE[adapter.index++];if(!event)return null;adapter.lastEvent={...event,receivedAt:new Date().toISOString()};return adapter.lastEvent}
