#!/bin/sh
set -eu

raw="${HEALTHCHECK_INTERVAL_MINUTES:-}"
interval=5

case "$raw" in
  '' ) interval=5 ;;
  *[!0-9]* ) interval=5 ;;
  * )
    if [ "$raw" -gt 0 ]; then
      interval="$raw"
    fi
    ;;
esac

api_base=$(printf '%s' "${API_BASE_URL:-}" | sed 's:/*$::')
escaped_api_base=$(printf '%s' "$api_base" | sed 's/\\/\\\\/g; s/"/\\"/g')

cat > /usr/share/nginx/html/config.json <<EOF
{
  "healthcheckIntervalMinutes": ${interval},
  "apiBaseUrl": "${escaped_api_base}"
}
EOF

# Compose keeps proxy_pass to host "api". Azure SPA and API use distinct FQDNs,
# so nginx must not resolve the Compose hostname at startup.
if [ -n "$api_base" ]; then
  cat > /etc/nginx/conf.d/default.conf <<'EOF'
server {
    listen 80;
    server_name _;
    root /usr/share/nginx/html;
    index index.html;

    location = /config.json {
        add_header Cache-Control "no-store";
        try_files $uri =404;
    }

    location / {
        try_files $uri $uri/ /index.html;
    }
}
EOF
fi
