# Dedicated-server DTLS certificate setup

The Matchmaker direct-IP path is configured to fail closed unless DTLS is enabled. Do not copy the private key into the Unity client, repository, Termux build output, or GitHub artifacts.

## Create a self-signed development certificate

Run this on a trusted development machine with OpenSSL:

```bash
openssl req -x509 -newkey rsa:3072 -sha256 -nodes \
  -keyout aravali-server-private-key.pem \
  -out aravali-server-certificate.pem \
  -days 365 \
  -subj "/CN=aravali-server"
```

The common name must match `MatchmakerClient.serverCommonName` (default: `aravali-server`). For production, use a certificate lifecycle/rotation process appropriate to the deployment and keep the public trust chain pinned.

## Configure the client

1. Copy only the public `aravali-server-certificate.pem` into the Unity project as a TextAsset-compatible `.txt` file, for example `Assets/Resources/Network/AaravaliServerCertificate.txt`. The client automatically loads `Resources/Network/AaravaliServerCertificate` if the inspector field is left empty.
2. Open the generated gameplay/menu scene's persistent NetworkManager object.
3. On `MatchmakerClient`, assign that public certificate file to `Trusted Server Certificate` and confirm `Server Common Name` matches the certificate subject.
4. The client configures `UnityTransport.SetClientSecrets` and `UseEncryption = true` before starting the direct dedicated-server connection. If the trust certificate is missing, it refuses the connection rather than falling back to plaintext.

## Configure the dedicated server

Inject the following environment variables through the dedicated-server hosting configuration, not through Unity project assets:

- `ARAVALI_SERVER_CERTIFICATE_PEM`: complete PEM certificate text.
- `ARAVALI_SERVER_PRIVATE_KEY_PEM`: complete PEM private-key text.

The server calls `UnityTransport.SetServerSecrets` and enables `UseEncryption` before binding the UDP listener. If either variable is absent, server startup fails closed. The server also loads the allocation's authoritative Matchmaker player list and verifies each connecting player's Unity Authentication RS256 JWT against Unity's JWKS before creating a player object.

Example for a local Linux test process (do not place this in a committed shell script):

```bash
export ARAVALI_SERVER_CERTIFICATE_PEM="$(cat aravali-server-certificate.pem)"
export ARAVALI_SERVER_PRIVATE_KEY_PEM="$(cat aravali-server-private-key.pem)"
```

## Important

- The self-signed certificate above is suitable for development/testing only. Rotate it before expiry and treat the private key as a production secret.
- Relay rooms already request the Relay `dtls` protocol in their RelayServerData.
- DTLS protects the transport and authenticates the server certificate. It does not prove that a client owns a valid Matchmaker ticket. The separate server-side Matchmaker membership/admission gate remains a public-launch blocker and must be implemented before claiming only ticketed players can join.
