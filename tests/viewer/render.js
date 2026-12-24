"use strict";
const fs = require("fs");
const vm = require("vm");

const [page, ...calls] = JSON.parse(fs.readFileSync(0, "utf8"));
const elements = new Map();
const element = () => ({
  innerHTML: "", textContent: "", children: [], classList: { add() {}, toggle() {} },
  appendChild(child) { this.children.push(child); }, replaceChildren() { this.children = []; }, querySelectorAll: () => [],
});
const byId = (id) => {
  if (!elements.has(id)) elements.set(id, element());
  return elements.get(id);
};
const context = vm.createContext({
  document: { getElementById: byId, createElement: element },
  fetch: () => new Promise(() => {}), setInterval, clearInterval,
});
vm.runInContext(page.slice(page.indexOf("<script>") + 8, page.lastIndexOf("</script>")), context);

const results = calls.map(({ before, after }) => {
  context.before = before;
  context.after = after;
  vm.runInContext(after === undefined
    ? 'renderStatic(before, "file.json")'
    : 'diffA = { text: before, name: "a.json" }; diffB = { text: after, name: "b.json" }; renderDiff()', context);
  return {
    html: byId(after === undefined ? "static-body" : "diff-body").innerHTML,
    banners: byId("banners").children.map((child) => child.textContent),
  };
});
process.stdout.write(JSON.stringify(results));
