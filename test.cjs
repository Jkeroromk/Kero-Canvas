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

const html=require('node:fs').readFileSync('home.html','utf8');
const classify=vm.runInNewContext('('+html.slice(html.indexOf('function isCampusResource('),html.indexOf('function render()'))+')');
for(const code of ['VAC','GRP_ENG','Career_Accelerator_Hub_2026FA','Online Tutoring Center']){
 assert.equal(classify({code,name:code}),true,code);
}
for(const code of ['CPT-101-001.2027WI','BIO 101','']){
 assert.equal(classify({code,name:'Intro to Programming',score:null}),false,code);
}
console.log('Campus grouping tests passed');

const detailSrc=require('node:fs').readFileSync('details.js','utf8');
async function detail(key,data,ok=true){
 const origin='https://canvas.example.org';
 let message,url;
 const request=vm.runInNewContext(detailSrc,{location:{origin},window:1,top:1,AbortSignal,
  chrome:{webview:{postMessage:m=>message=m}},fetch:async path=>{
   url=path;
   return {ok,text:async()=>JSON.stringify(data)};
  }});
 await request(origin,key);
 assert.equal(message.detail,key);
 return {url,data:message.data};
}
(async()=>{
 const a={id:8,name:'Quiz',description:'<p>Example</p>',submission:{score:0}};
 assert.equal((await detail('work:4',[a])).data[0].score,0);
 assert.equal((await detail('task:4:8',a)).data.description,'Example');
 assert.equal((await detail('modules:4',[{items:[{type:'Assignment',content_id:8}]}])).data[0].items[0].assignment,8);
 assert.equal((await detail('news:4',[{message:'<b>News</b>'}])).data[0].description,'News');
 assert.equal((await detail('inbox',[],false)).data,null);
 assert.match((await detail('thread:5',{messages:[]})).url,/auto_mark_as_read=false/);
 console.log('Detail tests passed');
})();
