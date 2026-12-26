// The built client at http://localhost:4200. An address without a file gets index.html, as in ng serve.
import { existsSync, readFileSync, statSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, join, normalize } from 'node:path';

const dist = process.argv[2];
const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.ico': 'image/x-icon' };

createServer((request, response) => {
  const path = normalize(new URL(request.url, 'http://localhost:4200').pathname);
  const file = join(dist, path);
  const real = existsSync(file) && statSync(file).isFile() ? file : join(dist, 'index.html');
  response.writeHead(200, { 'content-type': types[extname(real)] ?? 'application/octet-stream' });
  response.end(readFileSync(real));
}).listen(4200, 'localhost', () => console.log('client: http://localhost:4200'));
