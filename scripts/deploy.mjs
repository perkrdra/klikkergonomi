import { readFile } from 'node:fs/promises';
const account = process.env.CLOUDFLARE_ACCOUNT_ID;
const token = process.env.CLOUDFLARE_API_TOKEN;
if (!account || !token) throw new Error('Set CLOUDFLARE_ACCOUNT_ID and CLOUDFLARE_API_TOKEN in the deployment environment.');
if (!/^[a-f0-9]{32}$/.test(account)) throw new Error('Invalid Cloudflare account ID.');
const root = new URL('../', import.meta.url);
const metadata = JSON.parse(await readFile(new URL('cloudflare/metadata.json', root), 'utf8'));
const form = new FormData();
form.append('metadata', new Blob([JSON.stringify(metadata)], {type: 'application/json'}));
form.append('worker.mjs', new Blob([await readFile(new URL('cloudflare/worker.mjs', root))], {type:'application/javascript+module'}), 'worker.mjs');
for (const name of ['index.html', 'style.css', 'app.js', 'favicon.svg']) {
  form.append(name, new Blob([await readFile(new URL(`public/${name}`, root))], {type:'text/plain'}), name);
}
for (const name of ['fraunces.woff2', 'fraunces-italic.woff2', 'figtree.woff2']) {
  form.append(name, new Blob([await readFile(new URL(`public/fonts/${name}`, root))], {type:'application/octet-stream'}), name);
}
const response = await fetch(`https://api.cloudflare.com/client/v4/accounts/${account}/workers/scripts/klikkergonomi`, {
  method:'PUT', headers:{Authorization:`Bearer ${token}`}, body:form
});
const result = await response.json();
if (!response.ok || !result.success) throw new Error(`Deployment failed (HTTP ${response.status}); check token permissions and Cloudflare dashboard.`);
console.log(`Deployed klikkergonomi. Deployment: ${result.result.deployment_id}`);
