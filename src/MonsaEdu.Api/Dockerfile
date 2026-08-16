# =============================================================================
# Dockerfile لـ MonsaEdu.Api - لازم يتبني من جذر الريبو (docker build -f src/MonsaEdu.Api/Dockerfile .)
# عشان يقدر يوصل لباقي المشاريع (Application/Domain/Infrastructure) في src/. راجع docker-compose.yml
# اللي بيعمل build له تلقائي بالسياق الصح.
# =============================================================================

# ----- مرحلة البناء -----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# بننسخ ملفات الـ csproj بس الأول (قبل باقي الكود) عشان Docker layer caching - لو محدّثتش أي
# باكدج NuGet، الخطوة التالية (restore) هتتاخد من الكاش وميتعادش تحميلها من الإنترنت في كل بناء
COPY ["src/MonsaEdu.Api/MonsaEdu.Api.csproj", "src/MonsaEdu.Api/"]
COPY ["src/MonsaEdu.Application/MonsaEdu.Application.csproj", "src/MonsaEdu.Application/"]
COPY ["src/MonsaEdu.Domain/MonsaEdu.Domain.csproj", "src/MonsaEdu.Domain/"]
COPY ["src/MonsaEdu.Infrastructure/MonsaEdu.Infrastructure.csproj", "src/MonsaEdu.Infrastructure/"]
RUN dotnet restore "src/MonsaEdu.Api/MonsaEdu.Api.csproj"

COPY src/ src/
RUN dotnet publish "src/MonsaEdu.Api/MonsaEdu.Api.csproj" -c Release -o /app/publish --no-restore

# ----- مرحلة التشغيل (Runtime image أصغر بكتير من الـ SDK - مفيهاش أدوات بناء) -----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# curl مش متضمن افتراضيًا في صورة aspnet الرسمية (Debian slim) - محتاجينه بس لأمر HEALTHCHECK تحت.
# ffmpeg محتاجينه لتحويل فيديوهات الدروس المرفوعة لصيغة HLS تكيفية في الخلفية (بند 4 - البث
# التكيفي، راجع FfmpegVideoTranscodingService) - لو مش موجود، الميزة بتتعطّل تلقائيًا وقت
# التشغيل والفيديو الخام يفضل شغال عادي (Progressive Download) من غير ما حاجة تانية تتأثر
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ffmpeg \
    && rm -rf /var/lib/apt/lists/*

# مستخدم غير root للتشغيل - أمان أساسي (لو حد استغل ثغرة في التطبيق، مايبقاش عنده صلاحيات root
# جوه الكونتينر). الصورة الرسمية بتوفر مستخدم "app" جاهز بالـ UID ده افتراضيًا في net10.0
RUN mkdir -p /app/uploads /app/logs && chown -R app:app /app
USER app

COPY --from=build --chown=app:app /app/publish .

# ASPNETCORE_HTTP_PORTS بديل ASPNETCORE_URLS الأبسط للصور الرسمية - بيخلي Kestrel يسمع على HTTP بس
# على المنفذ ده جوه الكونتينر (الـ HTTPS/TLS بيتعامل معاه Nginx/reverse proxy برّه في الإنتاج عادةً)
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "MonsaEdu.Api.dll"]
