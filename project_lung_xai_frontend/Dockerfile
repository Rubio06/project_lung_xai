# Etapa de compilación
FROM node:22-alpine AS build
WORKDIR /app

# Copiar primero package*.json para cachear npm ci
COPY package.json package-lock.json ./
RUN npm ci

# Copiar el resto del código y compilar (producción + SSR)
COPY . .
RUN npm run build

# Etapa de ejecución
FROM node:22-alpine AS final
WORKDIR /app
ENV NODE_ENV=production
ENV PORT=4000

# El build SSR de Angular ya incluye sus dependencias en el bundle
COPY --from=build /app/dist/project_lung_xai_frontend ./dist/project_lung_xai_frontend

USER node
EXPOSE 4000

CMD ["node", "dist/project_lung_xai_frontend/server/server.mjs"]
