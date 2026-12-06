FROM node:22-alpine AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM nginxinc/nginx-unprivileged:stable-alpine
ENV API_UPSTREAM=http://api:8080 \
    WEB_LISTEN=8080 \
    WEB_TLS_CONFIG="" \
    NGINX_ENVSUBST_FILTER="^(API_UPSTREAM|WEB_LISTEN|WEB_TLS_CONFIG)$"
COPY --from=build /src/dist /usr/share/nginx/html
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
EXPOSE 8080
