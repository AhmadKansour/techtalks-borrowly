# Borrowly security review — 2026-12-21

## Authorization and isolation

The API suite already exercises login throttling, lockout, token invalidation, session ownership, role changes, equipment edits and deletion, borrowing decisions, participant chat access and notification broadcasts.

Extended two integration tests where the existing assertions left gaps.

- AuthorizationAndAdminIntegrationTests checks anonymous (401) and student (403) access to the admin chat list, chat detail and dispute list.
- NotificationsIntegrationTests checks that supplying another recipient's userId cannot select their unread inbox or mark their messages read. It checks the recipient's stored unread item after both the forbidden single update and the outsider's bulk update.

These tests exercise HTTP endpoints. Persistent SignalR connections and deployment-specific proxy rules remain outside this verification.

## Environment changes

- Local Compose publishes SQL Server, the development API and Vite on IPv4 loopback. It forwards the configured CORS origins and optional verification pepper. Keep this stack local.
- Only Development searches parent directories for .env and supplies localhost CORS defaults. For other environments inject settings through process variables or the host configuration provider. Set CORS_ALLOWED_ORIGINS to a comma-separated list of trusted HTTPS origins for cross-origin clients. An empty list gives no cross-origin permission.
- Production smoke check on loopback with no origins configured returned 204 without Access-Control-Allow-Origin for a localhost preflight and 404 for /openapi/v1.json. The sandbox account logged Windows Data Protection key decryption errors. Verify key access under the deployment identity.
- HTTPS redirection requires a known HTTPS port or enforcement at the ingress. The HTTP smoke check did not redirect. Verify TLS, host filtering and WebSocket origin restrictions at deployment. The public database readiness route remains available.
- Updated Microsoft.Extensions.Identity.Core and Microsoft.Bcl.Cryptography to 10.0.16 in Infrastructure. The local shared runtime is still 10.0.15. Install a patched .NET 10 runtime (10.0.16 or later) on hosts and rebuild deployment images per [Microsoft's advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg).

## Verification

Run dotnet test Borrowly.slnx with BORROWLY_TEST_BASE_CONNECTION_STRING targeting master on a disposable SQL Server instance with permission to create and drop test databases. The infrastructure suite requires this variable. The API fixture defaults to local SQL Express.

All 307 tests passed across runs (146 domain, 10 application, 15 infrastructure and 136 API). The infrastructure rerun used the explicit SQL Express setting. Compose configuration validation completed with a Docker user-config access warning. No deployed environment was tested.
