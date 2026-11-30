# Multi-stage Dockerfile for EkubCircle Angular 21 Single-Page Application
FROM node:20-alpine AS build
WORKDIR /app

# Copy dependency specifications and install
COPY package*.json ./
RUN npm ci

# Copy source and build production bundle
COPY . .
RUN npm run build -- --configuration=production

# Nginx stage for serving the production bundle
FROM nginx:alpine
COPY --from=build /app/dist/ekub-frontend/browser /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
