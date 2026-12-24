#!/bin/bash
set -e
KC=${KC_URL:-http://localhost:8080}
TOKEN=$(curl -s -X POST "$KC/realms/master/protocol/openid-connect/token" -d grant_type=password -d client_id=admin-cli -d username=admin -d password=admin123 | python3 -c 'import sys,json;print(json.load(sys.stdin)["access_token"])')
EXISTE=$(curl -s "$KC/admin/realms/mcp/users?username=admin-mcp" -H "Authorization: Bearer $TOKEN" | python3 -c 'import sys,json;d=json.load(sys.stdin);print(len(d))')
if [ "$EXISTE" = "0" ]; then
  curl -s -X POST "$KC/admin/realms/mcp/users" -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"username":"admin-mcp","email":"admin@acme.com","emailVerified":true,"enabled":true,"attributes":{"tenant":["acme"],"empresas":["acme","default"]}}' >/dev/null
fi
UUID=$(curl -s "$KC/admin/realms/mcp/users?username=admin-mcp" -H "Authorization: Bearer $TOKEN" | python3 -c 'import sys,json;print(json.load(sys.stdin)[0]["id"])')
curl -s -X PUT "$KC/admin/realms/mcp/users/$UUID" -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d "{\"id\":\"$UUID\",\"username\":\"admin-mcp\",\"email\":\"admin@acme.com\",\"emailVerified\":true,\"enabled\":true,\"attributes\":{\"tenant\":[\"acme\"],\"empresas\":[\"acme\",\"default\"]}}" >/dev/null
curl -s -X PUT "$KC/admin/realms/mcp/users/$UUID/reset-password" -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d '{"type":"password","value":"Pass123!","temporary":false}' >/dev/null
RID=$(curl -s "$KC/admin/realms/mcp/roles" -H "Authorization: Bearer $TOKEN" | python3 -c 'import sys,json;print([r["id"] for r in json.load(sys.stdin) if r["name"]=="Admin"][0])')
curl -s -X POST "$KC/admin/realms/mcp/users/$UUID/role-mappings/realm" -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -d "[{\"id\":\"$RID\",\"name\":\"Admin\"}]" >/dev/null
echo "usuario smoke ok $UUID"
