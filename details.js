(async function request(origin,key){
 if(window!==top||location.origin!==origin)return;
 const [type,id,item]=key.split(':');
 const path='courses/'+id;
 const endpoints={
  work:path+'/assignments?include[]=submission&order_by=due_at&per_page=100',
  task:path+'/assignments/'+item+'?include[]=submission',
  modules:path+'/modules?include[]=items&per_page=100',
  news:path+'/discussion_topics?only_announcements=true&per_page=50',
  inbox:'conversations?scope=inbox&per_page=50',
  thread:'conversations/'+id+'?auto_mark_as_read=false'
 };
 const send=data=>chrome.webview.postMessage({detail:key,data});
 const plain=s=>String(s||'').replace(/<br\s*\/?>|<\/(?:p|div|li|h\d)>/gi,'\n')
  .replace(/<[^>]*>/g,'').replace(/&nbsp;/g,' ').replace(/&quot;/g,'"').replace(/&#39;/g,"'")
  .replace(/&lt;/g,'<').replace(/&gt;/g,'>').replace(/&amp;/g,'&').trim();
 function assignment(a){
  const s=a.submission||{};
  return {id:a.id,title:a.name,date:a.due_at,points:a.points_possible,score:s.score,
   status:s.missing?'缺交':s.excused?'免交':({submitted:'已交',graded:'已评分',pending_review:'待批阅',unsubmitted:'未交'})[s.workflow_state],
   description:type==='task'?plain(a.description):undefined};
 }
 try{
  const r=await fetch('/api/v1/'+endpoints[type],{headers:{Accept:'application/json'},redirect:'error',signal:AbortSignal.timeout(15000)});
  if(!r.ok)throw Error();
  const v=JSON.parse((await r.text()).replace(/^while\(1\);/,''));
  if(type==='task')send(assignment(v));
  if(type==='work')send(v.map(assignment));
  if(type==='modules')send(v.map(m=>({title:m.name,id:m.id,items:m.items?.map(i=>({title:i.title,id:i.id,assignment:i.type==='Assignment'?i.content_id:null}))})));
  if(type==='news')send(v.map(n=>({title:n.title,description:plain(n.message),date:n.posted_at})));
  if(type==='inbox')send(v.map(t=>({title:t.subject||'无主题',id:t.id,description:t.last_message,date:t.last_message_at})));
  if(type==='thread')send(v.messages.map(m=>({title:v.participants.find(p=>p.id===m.author_id)?.name||'消息',description:m.body,date:m.created_at})));
 }catch{send(null)}
})
