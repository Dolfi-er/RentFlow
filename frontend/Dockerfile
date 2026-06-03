FROM node:22.14-slim AS base

COPY . /app
WORKDIR /app

FROM base AS prod-deps
RUN npm install --only=dev 

FROM base AS build
RUN npm install
RUN npm run build

FROM base
COPY --from=prod-deps /app/node_modules /app/node_modules
COPY --from=build /app/dist /app/dist

FROM nginx:1.29.4-alpine3.23
COPY nginx/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html


EXPOSE 8000
CMD ["nginx", "-g", "daemon off;"]