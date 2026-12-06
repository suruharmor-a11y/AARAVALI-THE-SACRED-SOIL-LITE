# Dedicated-server DTLS certificate setup

The Matchmaker direct-IP path is configured to fail closed unless DTLS is enabled. Do not copy the private key into the Unity client, repository, Termux build output, or GitHub artifacts.

## Create a development CA and server certificate

Run this on a trusted development machine with OpenSSL. Keep both private keys secure; only the CA public certificate is copied to clients.

```bash
# Root CA (keep this private key offline; it is not used by the game server)
openssl genrsa -out aravali-ca-private-key.pem 3072
openssl req -x509 -new -key aravali-ca-private-key.pem -sha256 -days 3650 \
  -out aravali-ca-certificate.pem \
  -subj "/CN=ARAVALI Dedicated Server Root CA" \
  -addext "basicConstraints=critical,CA:TRUE" \
  -addext "keyUsage=critical,keyCertSign,cRLSign"

# Server leaf key and CSR
openssl genrsa -out aravali-server-private-key.pem 3072
openssl req -new -key aravali-server-private-key.pem \
  -out aravali-server.csr -subj "/CN=aravali-server"

# Server certificate extensions
cat > aravali-server-extensions.cnf <<'EOF'
basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=DNS:aravali-server
EOF

# Sign the server certificate with the root CA
openssl x509 -req -in aravali-server.csr \
  -CA aravali-ca-certificate.pem -CAkey aravali-ca-private-key.pem \
  -CAcreateserial -out aravali-server-certificate.pem \
  -days 365 -sha256 -extfile aravali-server-extensions.cnf
```

The leaf certificate common name must match `MatchmakerClient.serverCommonName` (default: `aravali-server`). The client pins the CA certificate; the server uses the leaf certificate and its matching private key.

## Configure the client

1. Copy only the public `aravali-ca-certificate.pem` into the Unity project as a TextAsset-compatible `.txt` file, for example `Assets/Resources/Network/AaravaliServerCertificate.txt`. The client automatically loads `Resources/Network/AaravaliServerCertificate` if the inspector field is left empty.
2. Open the generated gameplay/menu scene's persistent NetworkManager object.
3. On `MatchmakerClient`, assign that public certificate file to `Trusted Server Certificate` and confirm `Server Common Name` matches the certificate subject.
4. The client configures `UnityTransport.SetClientSecrets` and `UseEncryption = true` before starting the direct dedicated-server connection. If the trust certificate is missing, it refuses the connection rather than falling back to plaintext.

## Configure the dedicated server

Inject the following environment variables through the dedicated-server hosting configuration, not through Unity project assets:

- `ARAVALI_SERVER_CERTIFICATE_PEM`: complete PEM leaf server-certificate text.
- `ARAVALI_SERVER_PRIVATE_KEY_PEM`: complete PEM private-key text.

The server calls `UnityTransport.SetServerSecrets` and enables `UseEncryption` before binding the UDP listener. If either variable is absent, server startup fails closed. The server also loads the allocation's authoritative Matchmaker player list and verifies each connecting player's Unity Authentication RS256 JWT against Unity's JWKS before creating a player object.

Example for a local Linux test process (do not place this in a committed shell script):

```bash
export ARAVALI_SERVER_CERTIFICATE_PEM="$(cat aravali-server-certificate.pem)"
export ARAVALI_SERVER_PRIVATE_KEY_PEM="$(cat aravali-server-private-key.pem)"
```

## Important

- The development CA and leaf certificate above are suitable for controlled testing only. For production, use a managed CA/certificate issuance and rotation process; keep the CA private key offline and the server private key in hosting secrets.
- Relay rooms already request the Relay `dtls` protocol in their RelayServerData.
- DTLS protects the transport and authenticates the server certificate. It does not prove that a client owns a valid Matchmaker ticket. The separate server-side Matchmaker membership/admission gate remains a public-launch blocker and must be implemented before claiming only ticketed players can join.
