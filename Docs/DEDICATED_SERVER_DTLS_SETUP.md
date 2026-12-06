# Dedicated-server DTLS certificate setup

The Matchmaker direct-IP path is configured to fail closed unless DTLS is enabled. Do not copy the private key into the Unity client, repository, Termux build output, or GitHub artifacts.

## Create a development CA and server certificate

The repository includes a Termux/Linux generator. In the project root run:

```bash
pkg install openssl   # Termux only; skip if OpenSSL is already installed
bash Tools/generate_dedicated_server_cert.sh
```

It creates:
- Public CA certificate at `Assets/Resources/Network/AaravaliServerCertificate.txt`, which the client auto-loads.
- Server leaf certificate and private key under `.secrets/`.
- An offline CA private key under `.secrets/` that must never be deployed to the game server.

The leaf certificate common name is `aravali-server`, matching `MatchmakerClient.serverCommonName`. The server uses the leaf certificate and key; clients pin only the CA public certificate. Keep both private keys secure and out of Git.

## Configure the client

1. The generator places the public CA certificate at `Assets/Resources/Network/AaravaliServerCertificate.txt`; the client automatically loads `Resources/Network/AaravaliServerCertificate` if the inspector field is left empty.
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
export ARAVALI_SERVER_CERTIFICATE_PEM="$(cat .secrets/aravali-server-certificate.pem)"
export ARAVALI_SERVER_PRIVATE_KEY_PEM="$(cat .secrets/aravali-server-private-key.pem)"
```

## Important

- The development CA and leaf certificate above are suitable for controlled testing only. For production, use a managed CA/certificate issuance and rotation process; keep the CA private key offline and the server private key in hosting secrets.
- Relay rooms already request the Relay `dtls` protocol in their RelayServerData.
- DTLS protects the transport and authenticates the server certificate. The server separately verifies the Unity Authentication token and checks its Player ID against the allocation's Matchmaker player list before spawning. Both checks are required.


## Player Authentication API access policy

Connection approval calls the Unity Get Player endpoint using the player's ID token. If your Unity project has a deny-by-default Access Control policy, allow only this read route for players:

```json
{
  "Sid": "AllowMatchServerPlayerLookup",
  "Effect": "Allow",
  "Action": ["Read"],
  "Principal": "Player",
  "Resource": "urn:ugs:player-auth:/v1/users/**"
}
```

The server spaces these lookups below Unity's 15-requests/second per-IP limit. Unity also documents a 600-requests/hour per-IP limit, so keep one allocation per dedicated-server instance and monitor API 429 responses. Any failed or denied lookup rejects the connection.
