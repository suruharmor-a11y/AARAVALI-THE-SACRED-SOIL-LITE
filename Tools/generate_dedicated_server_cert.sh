#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SECRETS_DIR="$ROOT/.secrets"
RESOURCE_DIR="$ROOT/Assets/Resources/Network"
CA_KEY="$SECRETS_DIR/aravali-ca-private-key.pem"
CA_CERT="$SECRETS_DIR/aravali-ca-certificate.pem"
SERVER_KEY="$SECRETS_DIR/aravali-server-private-key.pem"
SERVER_CSR="$SECRETS_DIR/aravali-server.csr"
SERVER_CERT="$SECRETS_DIR/aravali-server-certificate.pem"
EXT_FILE="$SECRETS_DIR/aravali-server-extensions.cnf"
PUBLIC_CLIENT_CERT="$RESOURCE_DIR/AaravaliServerCertificate.txt"

if ! command -v openssl >/dev/null 2>&1; then
  echo "OpenSSL is required. On Termux run: pkg install openssl"
  exit 1
fi

if [[ -e "$CA_KEY" || -e "$SERVER_KEY" || -e "$PUBLIC_CLIENT_CERT" ]]; then
  if [[ "${FORCE:-0}" != "1" ]]; then
    echo "Certificate files already exist. Set FORCE=1 only if you intend to rotate the CA and reconfigure every server."
    exit 1
  fi
fi

mkdir -p "$SECRETS_DIR" "$RESOURCE_DIR"
chmod 700 "$SECRETS_DIR"

# Root CA key is kept offline and is never injected into the game server.
openssl genrsa -out "$CA_KEY" 3072
openssl req -x509 -new -key "$CA_KEY" -sha256 -days 3650 \
  -out "$CA_CERT" \
  -subj "/CN=ARAVALI Dedicated Server Root CA" \
  -addext "basicConstraints=critical,CA:TRUE" \
  -addext "keyUsage=critical,keyCertSign,cRLSign"

# The dedicated server receives only this leaf key and certificate.
openssl genrsa -out "$SERVER_KEY" 3072
openssl req -new -key "$SERVER_KEY" -out "$SERVER_CSR" \
  -subj "/CN=aravali-server"

cat > "$EXT_FILE" <<'EOF'
basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=DNS:aravali-server
EOF

openssl x509 -req -in "$SERVER_CSR" \
  -CA "$CA_CERT" -CAkey "$CA_KEY" -CAcreateserial \
  -out "$SERVER_CERT" -days 365 -sha256 -extfile "$EXT_FILE"

# Only the public CA certificate is placed in Resources for client pinning.
cp "$CA_CERT" "$PUBLIC_CLIENT_CERT"
chmod 600 "$CA_KEY" "$SERVER_KEY"
chmod 644 "$CA_CERT" "$SERVER_CERT" "$PUBLIC_CLIENT_CERT"

echo
echo "DTLS certificate material generated."
echo "Client trust asset: $PUBLIC_CLIENT_CERT"
echo "Server certificate: $SERVER_CERT"
echo "Server private key: $SERVER_KEY"
echo
echo "Inject the following values into the Linux dedicated-server environment securely:"
echo "ARAVALI_SERVER_CERTIFICATE_PEM = contents of $SERVER_CERT"
echo "ARAVALI_SERVER_PRIVATE_KEY_PEM = contents of $SERVER_KEY"
echo
echo "Do NOT commit .secrets/, either private key, or server certificate/key environment values."
echo "The CA private key stays offline. To rotate the CA, update the client trust asset and every server deployment together."
