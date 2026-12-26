// The finished application in a real browser: real API, real SQL Server, real emails, no answer made up.
import { execFileSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { mkdirSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { chromium } from 'playwright';

const client = 'http://localhost:4200';
const api = 'https://localhost:5001/api/accounts/';
const anna = 'anna@example.com';
const mailFolder = join(process.env.RUNNER_TEMP, 'mail');
const shots = join('real-run', 'shots');
mkdirSync(shots, { recursive: true });

// Passwords of this run, never printed.
const words = {};
const password = name => words[name] ??= 'Aa_' + randomBytes(12).toString('hex');

const mask = text => {
  let result = String(text);
  for (const [name, value] of Object.entries(words)) result = result.replaceAll(value, `<${name}>`);
  return result
    .replace(/(token=)([^&"<\s]{8})[^&"<\s]*/g, '$1$2...')
    .replace(/eyJ[\w-]+\.[\w-]+\.[\w-]+/g, 'eyJ...')
    .replace(/CfDJ8[\w%+\/=-]{10,}/g, 'CfDJ8...');
};

let failed = 0, passed = 0;
const print = text => console.log(mask(text));
const show = value => typeof value === 'string' ? value.replaceAll('\n', ' / ') : JSON.stringify(value);
const see = (name, got, want) => {
  const good = want instanceof RegExp ? want.test(got) : typeof want === 'function' ? want(got) : JSON.stringify(got) === JSON.stringify(want);
  good ? passed++ : failed++;
  print(`${good ? 'PASS' : 'FAIL'}  ${name} | ${show(got)}${good || want instanceof RegExp || typeof want === 'function' ? '' : ' | expected ' + show(want)}`);
};
const note = (name, value) => print(`NOTE  ${name} | ${show(value)}`);
const section = async (name, work) => {
  console.log(`\n=== ${name}`);
  try { await work(); } catch (error) { failed++; print(`FAIL  ${name} stopped | ${error.message.split('\n').slice(0, 4).join(' / ')}`); }
  if (errors.length) note('console errors of the browser', [...new Set(errors.splice(0))]);
};

const sql = (query, ...options) =>
  execFileSync('bash', ['real-run/sql.sh', 'CompanyEmployees', 'SET NOCOUNT ON; ' + query, ...options], { encoding: 'utf8' }).trim();
const row = query => sql(query, '-h', '-1');
const state = () => row(`SELECT CONCAT('EmailConfirmed ', EmailConfirmed, ', TwoFactorEnabled ', TwoFactorEnabled, ', AccessFailedCount ', AccessFailedCount, ', LockoutEnd ',
  CASE WHEN LockoutEnd IS NULL THEN 'NULL' WHEN LockoutEnd > SYSDATETIMEOFFSET() THEN CONCAT('in ', DATEDIFF(second, SYSDATETIMEOFFSET(), LockoutEnd), ' s') ELSE 'in the past' END)
  FROM AspNetUsers WHERE Email = '${anna}'`);

// Emails
const mails = () => readdirSync(mailFolder).sort();
const readMail = file => {
  const text = readFileSync(join(mailFolder, file), 'latin1');
  const cut = text.indexOf('\r\n\r\n');
  const head = text.slice(0, cut).replace(/\r\n[ \t]+/g, ' ').split('\r\n');
  const header = name => head.find(h => h.toLowerCase().startsWith(name + ':'))?.slice(name.length + 1).trim() ?? '';
  let body = text.slice(cut + 4);
  const encoding = header('content-transfer-encoding').toLowerCase();
  if (encoding === 'quoted-printable') body = body.replace(/=\r\n/g, '').replace(/=([0-9A-F]{2})/gi, (_, hex) => String.fromCharCode(parseInt(hex, 16)));
  if (encoding === 'base64') body = Buffer.from(body, 'base64').toString();
  return { from: header('from'), to: header('to'), subject: header('subject'), type: header('content-type'), encoding, body: body.trim() };
};
const newMails = async work => {
  const before = mails().length;
  await work();
  return mails().slice(before).map(readMail);
};
const printMail = mail => {
  print(`      From: ${mail.from}\n      To: ${mail.to}\n      Subject: ${mail.subject}\n      Content-Type: ${mail.type}, ${mail.encoding || 'no transfer encoding'}\n      ${mail.body}`);
};
// The address that the browser opens when a reader clicks the link: a mail program decodes the HTML once.
const linkOf = mail => mail.body.match(/href="([^"]+)"/)[1].replaceAll('&amp;', '&').replace(/&#x([0-9A-F]+);/gi, (_, hex) => String.fromCodePoint(parseInt(hex, 16)));

// Browser
const browser = await chromium.launch();
const context = await browser.newContext({ ignoreHTTPSErrors: true, locale: 'en-US', viewport: { width: 1280, height: 800 } });
const outside = new Set();
await context.route(url => url.hostname !== 'localhost', route => { outside.add(new URL(route.request().url()).origin + new URL(route.request().url()).pathname); return route.abort(); });
const page = await context.newPage();
const errors = [];
page.on('console', message => { if (message.type() === 'error' || message.type() === 'warning') errors.push(message.text()); });
page.on('pageerror', error => errors.push('pageerror: ' + error.message));

const rest = () => page.waitForTimeout(400);
const address = () => page.url().replace(client, '');
const open = async path => { await page.goto(path.startsWith('http') ? path : client + path); await page.locator('app-menu nav').waitFor(); await rest(); };
const act = async (part, work) => {
  const [response] = await Promise.all([
    page.waitForResponse(r => r.request().method() !== 'OPTIONS' && r.url().toLowerCase().includes('/api/' + part), { timeout: 30000 }),
    work()
  ]);
  await rest();
  return response.status();
};
const fill = async values => { for (const [id, value] of Object.entries(values)) { await page.fill('#' + id, value); await page.locator('#' + id).blur(); } };
const button = name => page.getByRole('button', { name, exact: true });
// Not getByRole: the collapse directive writes aria-hidden on the closed menu, also on a wide screen where the button is visible.
const logout = () => page.locator('nav button', { hasText: 'Logout' });
const press = (part, name) => act(part, () => button(name).click());
const menuLink = async name => { await page.locator('nav a', { hasText: name }).click(); await rest(); };
const menu = async () => (await page.locator('nav').innerText()).split('\n').map(t => t.trim()).filter(Boolean).join(', ');
const alerts = async () => (await page.locator('[role=alert]').evaluateAll(list => list.map(e => (e.classList.contains('alert-danger') ? 'red: ' : 'green: ') + e.innerText.trim()))).join(' || ');
const hints = async () => (await page.locator('em').allInnerTexts()).join(', ');
const stored = () => page.evaluate(() => localStorage.getItem('token'));
const shot = name => page.screenshot({ path: join(shots, name + '.png') });
const claims = token => JSON.parse(Buffer.from(token.split('.')[1], 'base64url').toString());
const shortClaims = token => Object.entries(claims(token)).map(([key, value]) => `${key.split('/').pop()}: ${['exp', 'nbf', 'iat'].includes(key) ? 'a time' : JSON.stringify(value)}`).join(', ');
const login = async (name, user = anna) => { await fill({ username: user, password: password(name) }); return press('accounts/login', 'Login'); };
const post = async (action, body) => {
  const response = await context.request.post(api + action, { data: body });
  const text = await response.text();
  let json;
  try { json = JSON.parse(text); delete json.traceId; } catch { }
  return { status: response.status(), type: response.headers()['content-type'] ?? '', text: json ? JSON.stringify(json) : text, json };
};
const get = async (path, token) => {
  const response = await context.request.get('https://localhost:5001/api/' + path, token ? { headers: { Authorization: 'Bearer ' + token } } : {});
  return { status: response.status(), challenge: response.headers()['www-authenticate'] ?? '', text: await response.text() };
};
const register = async (email, name, first = 'Anna', last = 'Smith', confirm = name) => {
  await fill({ firstName: first, lastName: last, email, password: password(name), confirm: password(confirm) });
};

console.log('Chromium ' + browser.version());

await section('the start', async () => {
  await open('/');
  see('address of the first page', address(), '/home');
  see('menu', await menu(), 'Company-Employees Home, Companies, Privacy, Login, Register');
  await shot('01-home');
  const answer = await get('companies');
  see('GET api/companies without a token', `${answer.status}, WWW-Authenticate: ${answer.challenge}`, '401, WWW-Authenticate: Bearer');
  await menuLink('Companies');
  see('Companies without a login', address(), '/authentication/login?returnUrl=%2Fcompany%2Fcompanies');
  await menuLink('Privacy');
  see('Privacy without a login', address(), '/authentication/login?returnUrl=%2Fprivacy');
});

let confirmation;
await section('registration', async () => {
  await open('/');
  await menuLink('Register');
  see('address', address(), '/authentication/register');
  await fill({ email: 'anna', password: '' });
  see('hints of the empty form with "anna" as the email', await hints(), 'Please provide a valid email, Password is required');
  await fill({ firstName: 'Anna', lastName: 'Smith', email: anna, password: 'test', confirm: 'test1' });
  see('two different passwords', `${await hints()}, Register disabled: ${await button('Register').isDisabled()}`, 'Passwords must match, Register disabled: true');
  await fill({ confirm: 'test' });
  see('status for the password "test"', await press('accounts/registration', 'Register'), 400);
  see('the page', await alerts(), "red: Passwords must be at least 7 characters.\nPasswords must have at least one non alphanumeric character.\nPasswords must have at least one uppercase ('A'-'Z').");
  await shot('02-registration-errors');
  await register(anna, 'first password');
  let status;
  const arrived = await newMails(async () => { status = await press('accounts/registration', 'Register'); });
  see('status for a valid user', status, 201);
  see('the page after it', address(), '/authentication/login');
  see('emails that arrived', arrived.length, 1);
  confirmation = arrived[0];
  printMail(confirmation);
  see('subject', confirmation.subject, 'Email Confirmation token');
  see('link', linkOf(confirmation), /^http:\/\/localhost:4200\/authentication\/emailconfirmation\?token=CfDJ8[^&]+&email=anna@example\.com$/);
  note('escaped characters in the token of the link', [...new Set(linkOf(confirmation).match(/token=([^&]*)/)[1].match(/%[0-9A-F]{2}|[^\w%-]/gi) ?? [])]);
  see('the row in the database', state(), 'EmailConfirmed 0, TwoFactorEnabled 0, AccessFailedCount 0, LockoutEnd NULL');
  see('the role in the database', row(`SELECT r.Name FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id = ur.RoleId JOIN AspNetUsers u ON u.Id = ur.UserId WHERE u.Email = '${anna}'`), 'Viewer');
  await menuLink('Register');
  await register(anna, 'first password');
  see('status for the same user again', await press('accounts/registration', 'Register'), 400);
  see('the page', await alerts(), "red: Username 'anna@example.com' is already taken.\nEmail 'anna@example.com' is already taken.");
});

await section('login before the confirmation', async () => {
  await open('/authentication/login');
  see('right password, status', await login('first password'), 401);
  see('right password, the page', await alerts(), 'red: Email is not confirmed');
  await shot('03-not-confirmed');
  await login('wrong password');
  see('wrong password', await alerts(), 'red: Invalid Authentication');
  await login('wrong password', 'nobody@example.com');
  see('unknown user', await alerts(), 'red: Invalid Authentication');
  see('token in the local storage', await stored(), null);
  note('the row in the database', state());
});

await section('email confirmation', async () => {
  const confirm = link => act('accounts/emailconfirmation', () => open(link));
  await confirm('/authentication/emailconfirmation');
  see('the page without a query string', await alerts(), 'red: Invalid Email Confirmation Request');
  await confirm(linkOf(confirmation).replace('token=CfDJ8', 'token=CfDJ8x'));
  see('a changed token', await alerts(), 'red: Invalid Email Confirmation Request');
  await confirm(linkOf(confirmation));
  see('the link of the email', await alerts(), 'green: Your email has been successfully confirmed. Please click here to log in.');
  await shot('04-confirmed');
  see('the row in the database', state(), /^EmailConfirmed 1,/);
  await confirm(linkOf(confirmation));
  see('a second click on the link', await alerts(), 'green: Your email has been successfully confirmed. Please click here to log in.');
  await page.getByRole('link', { name: 'click here to log in.' }).click();
  await rest();
  see('click here to log in', address(), '/authentication/login');
});

let oldToken;
await section('login after the confirmation', async () => {
  await open('/');
  await menuLink('Companies');
  await fill({ username: '', password: '' });
  see('hints of the empty form', await hints(), 'Username is required, Password is required');
  see('wrong password, status', await login('wrong password'), 401);
  see('wrong password, the page', await alerts(), 'red: Invalid Authentication');
  const status = await act('companies', async () => { await fill({ username: anna, password: password('first password') }); await button('Login').click(); });
  see('Companies with the token, status', status, 200);
  see('address after the login', address(), '/company/companies');
  see('menu', await menu(), 'Company-Employees Home, Companies, Privacy, Logout');
  see('companies on the page', (await page.locator('tbody tr').evaluateAll(rows => rows.map(r => [...r.cells].slice(0, 2).map(c => c.innerText.trim()).join(' | ')))).sort().join('\n'),
    'Admin_Solutions Ltd | 312 Forest Avenue, BF 923 USA\nIT_Solutions Ltd | 583 Wall Dr. Gwynn Oak, MD 21207 USA');
  await shot('05-companies');
  oldToken = await stored();
  note('what the token holds', shortClaims(oldToken));
  see('failed attempts after the login', state(), 'EmailConfirmed 1, TwoFactorEnabled 0, AccessFailedCount 0, LockoutEnd NULL');
});

await section('refresh', async () => {
  const status = await act('companies', () => page.reload());
  see('Companies after a refresh, status', status, 200);
  see('address and menu', `${address()} ${await menu()}`, '/company/companies Company-Employees Home, Companies, Privacy, Logout');
});

await section('Privacy as a Viewer', async () => {
  let asked = 0;
  const count = request => { if (request.url().toLowerCase().includes('/privacy') && request.url().includes(':5001')) asked++; };
  page.on('request', count);
  await menuLink('Privacy');
  see('address', address(), '/forbidden?returnUrl=%2Fprivacy');
  see('the page', (await page.locator('app-forbidden').innerText()).replace(/\s+/g, ' ').trim(), 'Forbidden This page is forbidden for you. Please log in with a different user to access the requested page.');
  see('requests for the claims that reached the API', asked, 0);
  page.off('request', count);
  await shot('06-forbidden');
  const answer = await get('companies/privacy', oldToken);
  see('the API itself', `${answer.status} "${answer.text}"`, '403 ""');
});

await section('Administrator, with the query of part 4', async () => {
  const query = `INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT Id, 'c81f7a35-92be-4d48-b6a3-1e5d8f0c7b92'
FROM AspNetUsers
WHERE Email = 'anna@example.com'`;
  try { note('the query in sqlcmd as it comes', execFileSync('bash', ['real-run/sql.sh', 'CompanyEmployees', query], { encoding: 'utf8' }).trim()); }
  catch (error) { note('the query in sqlcmd as it comes FAILED', (error.stdout + error.stderr).trim()); sql(query, '-I'); }
  await open('/');
  await menuLink('Privacy');
  see('with the token from before', address(), '/forbidden?returnUrl=%2Fprivacy');
  await button('log in with a different user').click();
  await rest();
  see('log in with a different user', address(), /^\/authentication\/login/);
  note('menu there', await menu());
  await fill({ username: anna, password: password('first password') });
  see('claims, status', await act('companies/privacy', () => button('Login').click()), 200);
  see('address', address(), '/privacy');
  const lines = await page.locator('app-privacy li').allInnerTexts();
  print(lines.map(l => '      ' + l.replace(/(exp : ).*/, '$1<a time>')).join('\n'));
  see('lines on the page with a role', lines.filter(l => l.includes('/role')).map(l => l.split(' : ')[1]).sort().join(', '), 'Administrator, Viewer');
  await shot('07-privacy');
});

await section('logout', async () => {
  const token = await stored();
  let loads = 0;
  const count = () => loads++;
  page.on('load', count);
  await logout().click();
  await rest();
  page.off('load', count);
  see('address, menu', `${address()} ${await menu()}`, '/home Company-Employees Home, Companies, Privacy, Login, Register');
  see('token in the local storage', await stored(), null);
  see('page loads caused by the click', loads, 0);
  see('a copy of the token after the logout, api/companies', (await get('companies', token)).status, 200);
});

let reset;
await section('forgot password', async () => {
  await open('/authentication/login');
  await page.getByRole('link', { name: 'Forgot Password' }).click();
  await rest();
  see('address', address(), '/authentication/forgotpassword');
  await fill({ email: 'anna' });
  see('"anna" as the email', `${await hints()}, Submit disabled: ${await button('Submit').isDisabled()}`, 'Please provide a valid email, Submit disabled: true');
  let status;
  await fill({ email: 'nobody@example.com' });
  const none = await newMails(async () => { status = await press('accounts/forgotpassword', 'Submit'); });
  see('unknown address, status, emails', `${status}, ${none.length}`, '200, 0');
  const text = await alerts();
  see('unknown address, the page', text, 'green: If the account exists, the link has been sent, please check your email to reset your password.');
  await fill({ email: anna });
  const arrived = await newMails(async () => { status = await press('accounts/forgotpassword', 'Submit'); });
  see('known address, status, emails', `${status}, ${arrived.length}`, '200, 1');
  see('known address, the page says the same', (await alerts()) === text, true);
  await shot('08-forgot-password');
  reset = arrived[0];
  printMail(reset);
  see('subject', reset.subject, 'Reset password token');
  see('link', linkOf(reset), /^http:\/\/localhost:4200\/authentication\/resetpassword\?token=CfDJ8[^&]+&email=anna@example\.com$/);
});

await section('reset password', async () => {
  await open(linkOf(reset));
  await fill({ password: password('second password'), confirm: password('second password') });
  await fill({ password: password('other password') });
  see('the first password changes after the confirmation', `${await hints()}, Submit disabled: ${await button('Submit').isDisabled()}`, 'Passwords must match, Submit disabled: true');
  await fill({ password: 'abc', confirm: 'abc' });
  see('password "abc", status', await press('accounts/resetpassword', 'Submit'), 400);
  see('password "abc", the page', await alerts(), "red: Passwords must be at least 7 characters.\nPasswords must have at least one non alphanumeric character.\nPasswords must have at least one uppercase ('A'-'Z').");
  await fill({ password: password('second password'), confirm: password('second password') });
  see('good password, status', await press('accounts/resetpassword', 'Submit'), 200);
  see('good password, the page', await alerts(), 'green: Your password has been reset. Please click here to log in.');
  await shot('09-reset');
  await open(linkOf(reset));
  await fill({ password: password('third password'), confirm: password('third password') });
  see('the used link again, status', await press('accounts/resetpassword', 'Submit'), 400);
  see('the used link again, the page', await alerts(), 'red: Invalid token.');
  await open('/authentication/login');
  await login('first password');
  see('login with the old password', await alerts(), 'red: Invalid Authentication');
  see('login with the new password, status', await login('second password'), 200);
  see('address, menu', `${address()} ${await menu()}`, '/home Company-Employees Home, Companies, Privacy, Logout');
  await logout().click();
  await rest();
});

await section('lockout', async () => {
  await open('/');
  await menuLink('Companies');
  for (const [turn, text] of [[1, 'Invalid Authentication'], [2, 'Invalid Authentication'], [3, 'The account is locked out']]) {
    let status;
    const arrived = await newMails(async () => { status = await login('wrong password'); });
    see(`wrong password ${turn}`, `${status} ${await alerts()} (emails: ${arrived.length})`, `401 red: ${text} (emails: ${turn === 3 ? 1 : 0})`);
    note('the row in the database', state());
    if (arrived.length) { printMail(arrived[0]); see('link of the email', linkOf(arrived[0]), 'http://localhost:4200/authentication/forgotpassword'); see('subject', arrived[0].subject, 'Locked out account information'); }
  }
  await shot('10-locked-out');
  const more = await newMails(async () => {
    await login('second password');
    see('right password during the lockout', await alerts(), 'red: The account is locked out');
    await login('wrong password');
    see('wrong password during the lockout', await alerts(), 'red: The account is locked out');
  });
  see('emails during the lockout', more.length, 0);
  await open('/authentication/forgotpassword');
  await fill({ email: anna });
  const [mail] = await newMails(() => press('accounts/forgotpassword', 'Submit'));
  await open(linkOf(mail));
  await fill({ password: password('third password'), confirm: password('third password') });
  see('reset during the lockout, status', await press('accounts/resetpassword', 'Submit'), 200);
  see('the row in the database', state(), 'EmailConfirmed 1, TwoFactorEnabled 0, AccessFailedCount 0, LockoutEnd NULL');
  await page.getByRole('link', { name: 'click here to log in.' }).click();
  await rest();
  see('login right after the reset, status', await login('third password'), 200);
  see('menu', await menu(), 'Company-Employees Home, Companies, Privacy, Logout');
  await logout().click();
  await rest();
});

const codeOf = mail => mail.body.match(/>(\d{6})</)?.[1];
const wrong = code => String((Number(code) + 500000) % 1000000).padStart(6, '0');
let loginToken, goodCode;
await section('two-step verification', async () => {
  const query = `UPDATE AspNetUsers
SET TwoFactorEnabled = 1
WHERE Email = 'anna@example.com'`;
  try { note('the query in sqlcmd as it comes', execFileSync('bash', ['real-run/sql.sh', 'CompanyEmployees', query], { encoding: 'utf8' }).trim()); }
  catch (error) { note('the query in sqlcmd as it comes FAILED', (error.stdout + error.stderr).trim()); sql(query, '-I'); }
  see('the row in the database', state(), /TwoFactorEnabled 1/);

  await open('/authentication/twostepverification?returnUrl=%2F&provider=Email&email=anna@example.com');
  see('the page without a login', address(), /^\/authentication\/login/);

  await open('/');
  await menuLink('Companies');
  let status;
  const arrived = await newMails(async () => { status = await login('third password'); });
  see('login, status, emails', `${status}, ${arrived.length}`, '200, 1');
  see('address', address(), '/authentication/twostepverification?returnUrl=%2Fcompany%2Fcompanies&provider=Email&email=anna@example.com');
  see('token in the local storage', await stored(), null);
  goodCode = codeOf(arrived[0]);
  see('subject and code', `${arrived[0].subject}, ${goodCode?.length} digits`, 'Authentication token, 6 digits');
  print('      ' + arrived[0].body.replace(goodCode, '######'));

  const direct = await post('twostepverification', { email: anna, provider: 'Email', token: goodCode });
  see('straight to the API, right code, no login token', `${direct.status} ${direct.text}`, /^400 .*LoginToken/);
  const made = await post('twostepverification', { email: anna, provider: 'Email', token: goodCode, loginToken: 'made-up' });
  see('straight to the API, right code, a made-up login token', `${made.status} ${made.type} ${made.text}`, '400 text/plain; charset=utf-8 Invalid Request');

  await fill({ twoFactorCode: '' });
  see('empty code', await hints(), 'The Code is required');
  await fill({ twoFactorCode: wrong(goodCode) });
  see('wrong code, status', await press('accounts/twostepverification', 'Submit'), 400);
  see('wrong code, the page', await alerts(), 'red: Invalid Token Verification');
  await shot('11-two-step');
  see('failed attempts', state(), /AccessFailedCount 1/);
  await page.reload();
  await rest();
  see('the page after a refresh', address(), /^\/authentication\/twostepverification/);
  await fill({ twoFactorCode: goodCode });
  see('right code, Companies', await act('companies', () => button('Submit').click()), 200);
  see('address, menu', `${address()} ${await menu()}`, '/company/companies Company-Employees Home, Companies, Privacy, Logout');
  see('failed attempts', state(), /AccessFailedCount 0/);
  await logout().click();
  await rest();
});

await section('two-step verification: lockout and the login token', async () => {
  const first = await post('login', { email: anna, password: password('third password') });
  loginToken = first.json.loginToken;
  note('the answer of the login', JSON.stringify(first.json));
  see('the code of the email from before, once more', (await post('twostepverification', { email: anna, provider: 'Email', token: goodCode, loginToken })).status, 200);
  see('the same login token and code a second time', (await post('twostepverification', { email: anna, provider: 'Email', token: goodCode, loginToken })).status, 200);
  const provider = await post('twostepverification', { email: anna, provider: 'Phone', token: goodCode, loginToken });
  see('another provider', `${provider.status} ${provider.json?.errorMessage}`, '401 Invalid 2-Step Verification Provider.');

  await open('/authentication/login');
  await login('third password');
  see('address after a login without returnUrl', address(), '/authentication/twostepverification?returnUrl=%2F&provider=Email&email=anna@example.com');
  for (const [turn, text] of [[1, '400 red: Invalid Token Verification'], [2, '400 red: Invalid Token Verification'], [3, '401 red: The account is locked out']]) {
    let status;
    const arrived = await newMails(async () => { await fill({ twoFactorCode: wrong(goodCode) }); status = await press('accounts/twostepverification', 'Submit'); });
    see(`wrong code ${turn}`, `${status} ${await alerts()} (emails: ${arrived.map(m => m.subject).join(', ') || 'none'})`, `${text} (emails: ${turn === 3 ? 'Locked out account information' : 'none'})`);
  }
  see('the page stays', address(), /^\/authentication\/twostepverification/);
  await fill({ twoFactorCode: goodCode });
  await press('accounts/twostepverification', 'Submit');
  see('right code during the lockout', await alerts(), 'red: The account is locked out');
  see('the row in the database', state(), /LockoutEnd in \d+ s/);

  await open('/authentication/forgotpassword');
  await fill({ email: anna });
  const [mail] = await newMails(() => press('accounts/forgotpassword', 'Submit'));
  await open(linkOf(mail));
  await fill({ password: password('fourth password'), confirm: password('fourth password') });
  see('password reset, status', await press('accounts/resetpassword', 'Submit'), 200);
  const dead = await post('twostepverification', { email: anna, provider: 'Email', token: goodCode, loginToken });
  see('the login token after the password change', `${dead.status} ${dead.text}`, '400 Invalid Request');
});

await section('the external section of the Login page', async () => {
  outside.clear();
  await open('/authentication/login');
  await page.waitForTimeout(1500);
  see('heading', await page.locator('h2').innerText(), 'External Providers');
  see('the element of the library is there', await page.locator('asl-google-signin-button').count(), 1);
  see('hosts that the page asked for (blocked in this run)', [...outside].join(', '), 'https://accounts.google.com/gsi/client');
  await fill({ username: anna, password: 'x' });
  see('the password form still works', await button('Login').isEnabled(), true);
  await shot('12-login');
  const other = await post('externallogin', { provider: 'ANYTHING', idToken: 'not-a-token' });
  see('another provider, straight to the API', `${other.status} ${other.text}`, '400 Invalid External Authentication.');
  const broken = await post('externallogin', { provider: 'GOOGLE', idToken: 'not-a-token' });
  see('a broken ID token, straight to the API', `${broken.status} ${broken.text}`, '400 Invalid External Authentication.');
});

await section('the mail server is down (last, not in an article)', async () => {
  process.kill(Number(process.env.MAIL_PID));
  await open('/authentication/register');
  await register('mark@example.com', 'mark password', 'Mark', 'Jones');
  note('status', await press('accounts/registration', 'Register'));
  note('the page', `${address()} ${await alerts()}`);
  note('users in the database', row('SELECT STRING_AGG(Email, \', \') FROM AspNetUsers'));
});

await browser.close();
console.log(`\n${passed} PASS, ${failed} FAIL`);
process.exitCode = failed ? 1 : 0;
