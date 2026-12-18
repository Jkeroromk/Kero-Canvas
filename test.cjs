const vm=require('node:vm'),assert=require('node:assert/strict'),src=require('fs').readFileSync('sync.js','utf8');
async function run(origin,fail){
 let result, calls=0;
 const env={location:{origin},window:1,top:1,AbortSignal,document:{querySelector:()=>null},chrome:{webview:{postMessage:m=>result=m}},fetch:async path=>{
  calls++;
  const data=path.includes('profile')?{id:1,name:'Test'}:path.includes('todo')?[{assignment:{id:42,name:'Homework',course_id:2}}]:[{id:2,name:'Math',enrollments:[{type:'student',computed_current_score:0}]}];
  return {ok:!fail||!path.includes(fail),text:async()=>'while(1);'+JSON.stringify(data)}
 }};
 await vm.runInNewContext(src,env);
 return {calls,result};
}
(async()=>{
 const site='https://aacc.instructure.com';
 assert.equal((await run('https://login.microsoftonline.com')).calls,0);
 assert.equal((await run(site,'profile')).result,undefined);
 assert.equal((await run(site,'courses')).result.courses,null);
 const {result}=await run(site);assert.equal(result.courses[0].score,0);assert.equal(result.tasks[0].id,42);
 console.log('Mock sync tests passed');
})();
