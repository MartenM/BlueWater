# syntax=docker/dockerfile:1

FROM node:26-slim AS build
WORKDIR /app
RUN npm install -g pnpm@10.18.0
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml .npmrc ./
RUN pnpm install --frozen-lockfile
COPY . .
# Runtime-only vars (src/env.ts); placeholders satisfy build-time analysis, real values are set on the container.
RUN PUBLIC_API_BASE_URL=http://build-placeholder API_BASE_URL_INTERNAL=http://build-placeholder pnpm build

FROM node:26-slim AS runtime
WORKDIR /app
RUN npm install -g pnpm@10.18.0
ENV NODE_ENV=production
ENV PORT=3000
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml .npmrc ./
RUN pnpm install --frozen-lockfile --prod
COPY --from=build /app/build ./build
EXPOSE 3000
# PUBLIC_API_BASE_URL / API_BASE_URL_INTERNAL are read at request time via
# $app/env/* (declared in src/env.ts) — set them as container env vars for the target deployment.
CMD ["node", "build/index.js"]
