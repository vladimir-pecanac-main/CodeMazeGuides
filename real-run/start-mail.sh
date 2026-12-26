#!/usr/bin/env bash
# A small mail server on the runner under the name of appsettings.json (smtp.example.com, port 465, TLS on connect, login).
# Its certificate comes from a test authority that only this runner trusts. MailKit asks for a revocation list, so there is one.
set -euo pipefail
source "$RUNNER_TEMP/values.sh"
umask 077
ca="$RUNNER_TEMP/ca"
mkdir -p "$ca" "$RUNNER_TEMP/mail"
cp real-run/openssl.cnf "$ca/"
cd "$ca"
touch index.txt
echo 01 > crlnumber
openssl req -x509 -newkey rsa:2048 -nodes -days 2 -config openssl.cnf -extensions authority -subj "/CN=Test authority of this run" -keyout ca-private -out ca.crt 2> /dev/null
openssl req -newkey rsa:2048 -nodes -config openssl.cnf -subj "/CN=smtp.example.com" -keyout mail-private -out mail.csr 2> /dev/null
openssl x509 -req -in mail.csr -CA ca.crt -CAkey ca-private -set_serial 2 -days 2 -extfile openssl.cnf -extensions server -out mail.crt 2> /dev/null
openssl ca -gencrl -config openssl.cnf -keyfile ca-private -cert ca.crt -out list.txt 2> /dev/null
openssl crl -in list.txt -outform DER -out ca.crl
sudo install -m 644 ca.crt /usr/local/share/ca-certificates/test-authority.crt
sudo update-ca-certificates > /dev/null 2>&1
echo "127.0.0.1 smtp.example.com" | sudo tee -a /etc/hosts > /dev/null
sudo sysctl -q -w net.ipv4.ip_unprivileged_port_start=465
cd "$GITHUB_WORKSPACE"
nohup node real-run/mail-server.mjs > "$RUNNER_TEMP/mail.log" 2>&1 &
echo $! > "$RUNNER_TEMP/mail.pid"
sleep 2
cat "$RUNNER_TEMP/mail.log"
echo | openssl s_client -connect smtp.example.com:465 -servername smtp.example.com -verify_return_error -CApath /etc/ssl/certs 2> /dev/null | grep -E 'Verif(y|ication)' | sort -u
