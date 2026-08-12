# =============================================================================
# Dockerfile للفرونت اند - React + Vite، بيتبني كملفات ثابتة (dist/) وبيتقدّم بعدين عن طريق Nginx.
# لازم يتبني من مجلد frontend/ نفسه (docker build ./frontend) - راجع docker-compose.yml.
# =============================================================================

# ----- مرحلة البناء -----
FROM node:22-alpine AS build
WORKDIR /app

# بننسخ package.json/package-lock.json الأول بس عشان الكاش (نفس فكرة csproj في الباك اند)
COPY package*.json ./
RUN npm ci

COPY . .

# متغيرات VITE_* بتتقرأ وقت البناء نفسه (import.meta.env) مش وقت التشغيل - لازم تتبعت كـ
# build-time ARGs هنا (راجع docker-compose.yml: build.args)، مش ENV عادي في مرحلة nginx تحت
ARG VITE_API_URL
ARG VITE_SITE_URL
ARG VITE_GOOGLE_CLIENT_ID
ARG VITE_FACEBOOK_APP_ID
ENV VITE_API_URL=$VITE_API_URL \
    VITE_SITE_URL=$VITE_SITE_URL \
    VITE_GOOGLE_CLIENT_ID=$VITE_GOOGLE_CLIENT_ID \
    VITE_FACEBOOK_APP_ID=$VITE_FACEBOOK_APP_ID

RUN npm run build

# ----- مرحلة التقديم -----
FROM nginx:1.27-alpine AS runtime

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -qO- http://localhost:80/ >/dev/null || exit 1
