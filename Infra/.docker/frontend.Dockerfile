FROM --platform=$BUILDPLATFORM node:26.13.1-trixie-slim AS build
COPY Frontend/package.json /src/Frontend/
RUN npm install --global "npm@$(node -p "require('/src/Frontend/package.json').devEngines.packageManager.version")"

WORKDIR /src/Frontend
COPY Frontend/package-lock.json Frontend/.npmrc ./
RUN npm ci --strict-allow-scripts
COPY Frontend/ ./
RUN npm run build -- web && npm run build -- admin

FROM nginx/nginx-unprivileged:1.30.8-alpine AS frontend
ARG NGINX_UID=101
USER root
RUN apk upgrade --no-cache
USER $NGINX_UID
COPY Infra/.docker/nginx/default.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/Frontend/dist/web/browser /usr/share/nginx/kb-agent
COPY --from=build /src/Frontend/dist/admin/browser /usr/share/nginx/kb-agent/admin
