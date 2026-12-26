// SMTP over TLS with a login. Each message goes to a file; nothing leaves the runner.
import { readFileSync, writeFileSync } from 'node:fs';
import { createServer as createHttp } from 'node:http';
import { join } from 'node:path';
import { createServer } from 'node:tls';

const temp = process.env.RUNNER_TEMP;
const user = 'no-reply@example.com';
const password = process.env.MAIL_PW;
let stored = 0;

createHttp((request, response) => {
  console.log(`revocation list: ${request.method} ${request.url}`);
  response.writeHead(200, { 'content-type': 'application/pkix-crl' });
  response.end(readFileSync(join(temp, 'ca', 'ca.crl')));
}).listen(8089);

createServer({
  key: readFileSync(join(temp, 'ca', 'mail-private')),
  cert: readFileSync(join(temp, 'ca', 'mail.crt'))
}, socket => {
  let buffer = '', loggedIn = false, inData = false, waitingForLogin = false, from = '', to = [];
  const say = text => socket.write(text + '\r\n');
  const login = text => {
    const [, name, given] = Buffer.from(text, 'base64').toString().split('\0');
    loggedIn = name === user && given === password;
    console.log(`login as ${name}: ${loggedIn ? 'accepted' : 'refused'}`);
    say(loggedIn ? '235 2.7.0 Accepted' : '535 5.7.8 Refused');
  };
  const store = () => {
    const end = buffer.indexOf('\r\n.\r\n');
    if (end < 0) return false;
    const text = buffer.slice(0, end).replace(/^\.\./gm, '.');
    buffer = buffer.slice(end + 5);
    inData = false;
    stored++;
    writeFileSync(join(temp, 'mail', `${String(stored).padStart(3, '0')}.eml`), text, 'latin1');
    console.log(`message ${stored}: from ${from} to ${to.join(', ')}`);
    say('250 2.0.0 Stored');
    return true;
  };
  const command = line => {
    const word = line.slice(0, 4).toUpperCase();
    if (waitingForLogin) { waitingForLogin = false; return login(line); }
    if (word === 'EHLO') return say('250-smtp.example.com\r\n250-8BITMIME\r\n250 AUTH PLAIN');
    if (word === 'HELO') return say('250 smtp.example.com');
    if (word === 'AUTH') {
      const first = line.split(' ')[2];
      if (first) return login(first);
      waitingForLogin = true;
      return say('334 ');
    }
    if (word === 'QUIT') { say('221 2.0.0 Bye'); return socket.end(); }
    if (word === 'NOOP') return say('250 2.0.0 OK');
    if (word === 'RSET') { to = []; return say('250 2.0.0 OK'); }
    if (!loggedIn) return say('530 5.7.0 Log in first');
    if (word === 'MAIL') { from = line.match(/<(.*?)>/)?.[1]; to = []; return say('250 2.1.0 OK'); }
    if (word === 'RCPT') { to.push(line.match(/<(.*?)>/)?.[1]); return say('250 2.1.5 OK'); }
    if (word === 'DATA') { inData = true; return say('354 Go on'); }
    return say('502 5.5.2 Not known');
  };
  socket.on('error', error => console.log('connection: ' + error.message));
  socket.on('data', chunk => {
    buffer += chunk.toString('latin1');
    while (true) {
      if (inData) { if (!store()) return; continue; }
      const end = buffer.indexOf('\r\n');
      if (end < 0) return;
      const line = buffer.slice(0, end);
      buffer = buffer.slice(end + 2);
      command(line);
    }
  });
  say('220 smtp.example.com ESMTP');
}).listen(465, () => console.log('mail server: smtp.example.com:465, TLS on connect, login needed'));
