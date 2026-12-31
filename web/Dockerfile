# The website: Node builds it, nginx serves it (ADR-0038).
# Build context: the folder web/ (docker-compose.yml sets it).
#   docker compose build web

ARG NODE_IMAGE
ARG NGINX_IMAGE

# ---------------------------------------------------------------
# Build stage
# ---------------------------------------------------------------
FROM ${NODE_IMAGE} AS build
WORKDIR /web

# First only what names the packages, so this layer stays cached until one of them changes. No package needs its install
# script here, and our own one only sets the commit hook.
COPY package.json package-lock.json .npmrc ./
# The packages live in a cache of the builder, outside the layers: an install that a bad connection stops goes on where it ended.
RUN --mount=type=cache,id=orderflow-npm,target=/root/.npm \
    npm ci --ignore-scripts --no-audit --no-fund

# The addresses that the browser calls. The build writes them into the files: after a change, build the image again.
ARG VITE_API_ORIGIN
ARG VITE_KEYCLOAK_ORIGIN
COPY . .
# Not "npm run build": it also checks the types of the tests, which read files outside this folder. The CI does that.
RUN npx vite build

# ---------------------------------------------------------------
# Runtime stage
# ---------------------------------------------------------------
FROM ${NGINX_IMAGE} AS final

# The same addresses for the Content-Security-Policy, so it always fits the files.
ARG VITE_API_ORIGIN
ARG VITE_KEYCLOAK_ORIGIN
ARG WEB_CONTAINER_PORT
COPY nginx/nginx.conf.template /tmp/
# Only these names are replaced: every other $ is a variable of nginx.
RUN envsubst '$VITE_API_ORIGIN $VITE_KEYCLOAK_ORIGIN $WEB_CONTAINER_PORT' < /tmp/nginx.conf.template > /etc/nginx/nginx.conf \
    && rm /tmp/nginx.conf.template

# Files stay owned by root, so the nginx user can read them but not change them.
COPY --from=build /web/dist /srv/web

USER nginx
# A mistake in the configuration stops the build, not the container.
RUN nginx -t

# The entrypoint of the image prepares templates and needs to write to /etc/nginx. Ours are ready.
ENTRYPOINT ["nginx", "-g", "daemon off;"]
