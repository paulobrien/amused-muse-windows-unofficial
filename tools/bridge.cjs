// Parse the packaged modules as data. Do not import or evaluate any Muse code.
const fs = require('node:fs');
const acorn = require(process.env.ACORN_PATH || 'acorn');
const path = require('node:path');
const html = fs.readFileSync(path.join(__dirname, '../build/web/index.html'), 'utf8');
const chunks = html.split('<script type="text/plain" data-endo-chunks>')[1]
    .split('</script>')[0].split('\n//# endo-chunk=').slice(1).map(chunk => {
        const nl = chunk.indexOf('\n');
        return [chunk.slice(0,nl), chunk.slice(nl+1)];
    });
const main = chunks.find(([_,s]) => s.includes('window.endoHatch='));
if (!main) throw Error('Desktop entry not found');
const api = {}, events = {}, surface = [], dynamic = [];
const key = node => {
    if (node?.type === 'Identifier') return node.name;
    if (node?.type === 'Literal') return node.value;
    if (node?.type === 'TemplateLiteral' && !node.expressions.length) return node.quasis[0].value.cooked;
};
function walk(node, visit) {
    if (!node?.type) return;
    visit(node);
    for (const v of Object.values(node)) {
        if (Array.isArray(v)) v.forEach(n => walk(n,visit));
        else if (v && typeof v === 'object') walk(v,visit);
    }
}
function parse(s) { return acorn.parse(s, {ecmaVersion:'latest',sourceType:'module'}); }
function getProps(obj) {
    return Object.fromEntries(obj.properties.filter(p => p.type === 'Property' &&
        !p.computed && typeof key(p.key) === 'string').map(p => [key(p.key),p.value]));
}
const safe = name => !/auth|account|log(in|out)|pass|pin|vault|secret|token|cvm|card|creden|lease|gateway|recovery|vm|privatekey|session|cookie|activat|wallet|payment|security|clipboard|paste|locked|attest|vesta/i.test(name);
const ast = parse(main[1]);
let dispatcher, bindings = new Set(), initKeys = new Set();
walk(ast, node => {
    if (node.type === 'FunctionDeclaration' &&
        main[1].slice(node.start,node.start+180).includes('messageHandlers?.endoHatch;') &&
        main[1].slice(node.start,node.start+210).includes('.postMessage(')) dispatcher = node.id.name;
    if (node.type !== 'VariableDeclarator' || node.init?.type !== 'ObjectExpression') return;
    const props = getProps(node.init);
    if (!props.init || !props.setTheme || !props.setComposerInset || !props.openSettingsTab) return;
    if (!main[1].slice(node.end,node.end+90).includes('window.endoHatch='+node.id.name)) return;
    for (const [name,value] of Object.entries(props)) {
        api[name] = {parameters: safe(name) && value.params ? value.params.length : null,
                     valueKind: value.type};
    }
    const arg = props.init.params[0].name;
    walk(props.init.body, n => {
        if (n.type === 'MemberExpression' && n.object.name === arg && !n.computed &&
            safe(n.property.name)) initKeys.add(n.property.name);
    });
});
if (!dispatcher || !api.init) throw Error('Desktop bridge shape changed');
for (const stmt of ast.body) if (stmt.type === 'ExportNamedDeclaration')
    for (const exp of stmt.specifiers) if (key(exp.local) === dispatcher) bindings.add(key(exp.exported));

function collect([name,source], tree, names) {
    surface.push(name);
    walk(tree, n => {
        if (n.type !== 'CallExpression' || n.callee.type !== 'Identifier' || !names.has(n.callee.name)) return;
        const arg = n.arguments[0];
        const props = arg?.type === 'ObjectExpression' ? getProps(arg) : {};
        const action = props.action && props.action.type !== 'Identifier' && key(props.action);
        if (!action || !/^[A-Za-z]\w+$/.test(action)) { dynamic.push(name); return; }
        const record = events[action] ||= {uses:0, modules:[], keys:[], spread:false};
        record.uses++;
        if (!record.modules.includes(name)) record.modules.push(name);
        if (safe(action)) for (const k of Object.keys(props))
            if (k !== 'action' && safe(k) && !record.keys.includes(k)) record.keys.push(k);
        if (arg.properties.some(p=>p.type==='SpreadElement')) record.spread = true;
    });
}
collect(main,ast,new Set([dispatcher]));
for (const chunk of chunks) {
    if (chunk===main || !chunk[1].includes(main[0]) ||
        !Array.from(bindings).some(b => chunk[1].includes(b))) continue;
    const tree = parse(chunk[1]), names = new Set();
    for (const stmt of tree.body) if (stmt.type === 'ImportDeclaration' &&
        stmt.source.value === '@endo-chunk/'+main[0]) {
        for (const ref of stmt.specifiers) if (bindings.has(key(ref.imported))) names.add(key(ref.local));
    }
    if (names.size) collect(chunk,tree,names);
}
console.log(JSON.stringify({api, events, presentationKeys:[...initKeys].sort(),
    desktopModules:surface, modules:chunks.length, unresolvedCalls:dynamic.length}));
