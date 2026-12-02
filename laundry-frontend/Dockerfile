# Build stage
FROM node:20-alpine AS build
WORKDIR /app

# VITE_API_BASE_URL = "/api" → FE gọi relative path, nginx sẽ proxy đến backend
ARG VITE_API_BASE_URL=/api
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL

# Copy package files
COPY package*.json ./

# Install dependencies — npm ci cho build tái lập được từ package-lock.json
RUN npm ci

# Copy source code
COPY . .

# Build the application
RUN npm run build

# Production stage
FROM nginx:alpine

# Copy built files from build stage
COPY --from=build /app/dist /usr/share/nginx/html

# Copy nginx config template (dùng envsubst để inject NGINX_BACKEND_HOST lúc runtime)
COPY nginx.conf /etc/nginx/templates/default.conf.template

# Expose port 80
EXPOSE 80

# envsubst thay thế NGINX_BACKEND_HOST trong config rồi start nginx
CMD ["/bin/sh", "-c", "envsubst '${NGINX_BACKEND_HOST}' < /etc/nginx/templates/default.conf.template > /etc/nginx/conf.d/default.conf && nginx -g 'daemon off;'"]
