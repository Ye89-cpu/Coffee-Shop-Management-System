(() => {
  for (const table of document.querySelectorAll('table[data-admin-list]')) {
    const rows = [...table.tBodies[0].rows].filter(r => !r.querySelector('[colspan]'));
    if (!rows.length) continue;
    const frame = table.closest('.table-responsive') || table;
    const bar = document.createElement('div'), pager = document.createElement('nav');
    bar.className = pager.className = 'd-flex flex-wrap align-items-center gap-2 my-3 d-print-none';
    frame.before(bar);
    frame.after(pager);
    const input = document.createElement('input');
    if (table.dataset.adminList) {
      input.type = 'search';
      input.placeholder = 'Search · ' + table.dataset.adminList;
      input.setAttribute('aria-label',input.placeholder);
      input.className = 'form-control w-auto';
      bar.append(input);
    }
    const labels = [...new Set([...(table.dataset.options||'').split('|'),...rows.map(r => r.dataset.tag)].filter(Boolean))].sort();
    let tag = '', page = 0;
    function button(parent, label, fn) {
      const b = document.createElement('button');
      b.type='button'; b.className='btn btn-sm btn-outline-dark'; b.textContent=label;
      b.onclick=fn; parent.append(b); return b;
    }
    const filters = labels.length>1 ? ['',...labels].map(key=>[key,button(bar,key,()=>{tag=key;reset();})]) : [];
    const info = document.createElement('span');
    info.className='me-auto small'; info.setAttribute('role','status'); pager.append(info);
    const prev=button(pager,'Previous',()=>{page--;draw();});
    const next=button(pager,'Next',()=>{page++;draw();});
    function reset(){page=0;draw();}
    function draw(){
      const q=input.value.trim().toLowerCase();
      const found=rows.filter(r=>r.textContent.toLowerCase().includes(q));
      for(const [key,b] of filters){
        b.textContent=(key||'All')+' · '+found.filter(r=>!key||r.dataset.tag===key).length;
        b.classList.toggle('active',tag===key);
        b.setAttribute('aria-pressed',String(tag===key));
      }
      const results=found.filter(r=>!tag||r.dataset.tag===tag);
      const visible=new Set(results.slice(page*10,page*10+10));
      rows.forEach(r=>r.hidden=!visible.has(r));
      info.textContent=results.length ? results.length+' results · Page '+(page+1)+' of '+Math.ceil(results.length/10) : 'No matches. Clear your search or choose All.';
      prev.disabled=page===0;next.disabled=page*10+10>=results.length;
      prev.hidden=next.hidden=results.length<=10;
    }
    input.oninput=reset; draw();
  }
})();
