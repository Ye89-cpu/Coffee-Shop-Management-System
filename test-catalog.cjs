const assert = require("node:assert/strict");
function element(dataset={}) {
    return { dataset, value:"", focus(){}, setAttribute(k,v){this[k]=v;},
        addEventListener(event, fn){this[event]=fn;} };
}
const groups=["","1","2"].map(group=>element({group}));
const cards=[element({category:"1",name:"Iced Latte Coffee Milk"}),
             element({category:"2",name:"Cake Bakery ချောကလက်"})];
cards[0].quantity=2;
const fields={menuSearch:element(),matchCount:element(),noSearchResults:element(),clearFilters:element()};
global.document={getElementById:id=>fields[id],querySelectorAll:s=>s.includes("chips")?groups:cards};
global.window=element();
require("./YncCafe/wwwroot/js/catalog.js");
const shown=()=>cards.map(c=>!c.hidden);
assert.deepEqual(shown(),[true,true]);
groups[2].click();
assert.deepEqual(shown(),[false,true]);
fields.menuSearch.value="mILK";fields.menuSearch.input();
assert.deepEqual(shown(),[false,false]);
assert.equal(fields.noSearchResults.hidden,false);
groups[0].click();
assert.deepEqual(shown(),[true,false]);
fields.menuSearch.value="ချော";fields.menuSearch.input();
assert.deepEqual(shown(),[false,true]);
fields.clearFilters.click();
assert.deepEqual(shown(),[true,true]);
assert.equal(cards[0].quantity,2);
console.log("Catalog checks passed");
