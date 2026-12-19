# ---- Build stage: Node builds the Angular app into static files ----
FROM node:24-alpine AS build
WORKDIR /app

# Install dependencies first, so this layer is cached until package-lock.json changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npx ng build --configuration production

# ---- Runtime stage: nginx serves the files and forwards /api to the API container ----
# The "unprivileged" image runs nginx as a non-root user, listening on port 8080.
FROM nginxinc/nginx-unprivileged:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/frontend/browser /usr/share/nginx/html
EXPOSE 8080
