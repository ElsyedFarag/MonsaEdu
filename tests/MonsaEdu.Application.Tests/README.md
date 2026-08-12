# MonsaEdu.Application.Tests

أول مشروع اختبارات في الحل - بيغطي أهم Handlers من ناحية منطق العمل الحرج:

- **Auth/LoginCommandHandlerTests**: تسجيل الدخول (بيانات صحيحة/غلط، حساب معطّل، تفعيل 2FA، الدخول برقم الهاتف).
- **Auth/TwoFactorPolicyTests**: منطق القرار البحت "مين لازم يعمل 2FA؟" (مفيش حتى قاعدة بيانات هنا).
- **Exams/SubmitExamAttemptCommandHandlerTests**: التصحيح التلقائي (MCQ صح/غلط)، تعليق التصحيح للأسئلة المقالية، منع مضاعفة الدرجة بتكرار نفس السؤال، انتهاء وقت الامتحان، ومنع طالب من تسليم محاولة طالب تاني.
- **Payments/RefundPaymentCommandHandlerTests**: استرجاع دفعة ناجحة (خصم نصيب المدرس 70%، سماح برصيد سالب لو كان سحبه بالفعل)، إلغاء الاشتراك المرتبط، استرجاع رصيد محفظة الإحالة المستخدم، عكس مكافأة الإحالة لو الدفعة دي كانت اللي كافأتها، ومنع استرجاع دفعة معلّقة/مسترجعة بالفعل.
- **Auth/RegisterCommandHandlerTests**: تسجيل مستخدم جديد (طالب) وربطه بدور Student، تكرار البريد/الهاتف، كود الإحالة الصحيح (بيعمل سجل Referral بـ Pending) والغلط (بيتجاهل بصمت)، توليد كود إحالة فريد لكل طالب، وإرسال كود التحقق تلقائيًا للقناة المتاحة (بريد/هاتف) عن طريق الـ Mediator.
- **Auth/RefreshTokenCommandHandlerTests**: تجديد ناجح مع تدوير التوكن (Rotation) والحفاظ على نفس SessionId، توكن غير معروف/منتهي/ملغى من قبل، وحساب معطّل (بيتأكد إن التوكن القديم بيتبطّل حتى لو الحساب معطّل، لكن مفيش توكن جديد بيتصدر).
- **Payments/InitiatePaymentCommandHandlerTests**: التحقق من قناة تواصل مؤكدة قبل الدفع، منع الاشتراك المزدوج، الكوبونات (نسبة/منتهي/مستخدم قبل كده لنفس المستخدم/بيتخطى الحد الأقصى/لمادة تانية)، الخصم التلقائي للإحالة أول عملية دفع (وعدم تراكمه مع كوبون يدوي أو لو دفع قبل كده)، استخدام رصيد محفظة الإحالة (وعدم تجاوز قيمة المادة)، والتفعيل التلقائي (Auto-confirm) لما الخصم يوصل 100% بدل ما يستدعي بوابة الدفع.
- **Payments/ConfirmPaymentCommandHandlerTests**: تفعيل الاشتراك + إنشاء فاتورة + إضافة نصيب المدرس عند النجاح، فشل الدفع مع استرجاع رصيد محفظة الإحالة المستخدم، زيادة عداد استخدام الكوبون، مكافأة الإحالة لأول عملية دفع ناجحة (وعدم تكرارها لو دفع قبل كده أو لو النظام معطّل)، ومنع معالجة نفس الدفعة مرتين.
- **Attendance/MarkAttendanceCommandHandlerTests**: تسجيل حضور/غياب/تأخير جديد، منح نقاط تحفيز للحاضر بس (مش الغائب/المتأخر)، تحديث سجل موجود بدل تكراره، منع مدرس مش صاحب الجلسة، وامتحان بث غير موجود.
- **Validators/CommandValidatorsTests**: اختبارات FluentValidation منفصلة تمامًا عن الـ Handlers (بدون قاعدة بيانات) لقواعد التحقق الأساسية (حقول مطلوبة، حدود الطول، أرقام موجبة) للأوامر المذكورة فوق بالإضافة لـ Login وSubmitExamAttempt.

## طريقة التشغيل

```bash
cd MonsaEdu
dotnet test tests/MonsaEdu.Application.Tests
```

## الفلسفة

- بنستخدم `ApplicationDbContext` الحقيقي فوق **EF Core InMemory** (`TestDbContextFactory`) بدل ما نعمل Mock للـ `DbSet` يدويًا - كده بنختبر ضد نفس الـ Query Filters (الحذف الناعم) وسلوك العلاقات الحقيقي.
- بدائل يدوية بسيطة (`Common/Fakes.cs`) للواجهات الصغيرة (`IPasswordHasher`, `IJwtService`, `INotificationDispatcher`, `IGamificationService`) بدل مكتبة Mocking خارجية - تقليل الاعتماديات.
- كل اختبار بياخد قاعدة بيانات InMemory منفصلة تمامًا (اسم عشوائي)، فمفيش تداخل بين الاختبارات ولا داعي لـ `IClassFixture`/ترتيب تنفيذ معيّن.

## ⚠️ ملاحظة مهمة

مشروع الاختبارات ده اتكتب يدويًا بناءً على قراءة الكود الفعلي للـ Handlers والـ Entities، لكن **لسه ما اتشغّلش فعليًا** هنا (بيئة الكتابة مالهاش اتصال بـ .NET SDK ولا NuGet). شغّل `dotnet test` عندك محليًا وتأكد إن كل حاجة بتتبني وبتعدي قبل ما تعتمد عليه - وده نفس التنويه اللي باقي الـ README الرئيسي بيطبّقه على تكاملات S3/Redis/Paymob.

## الخطوة الجاية

الأولويات المنطقية لتوسيع التغطية بعد كده:
- `RegisterParentCommand`/`RegisterTeacherCommand`/`SocialLoginCommand`/`ChangePasswordCommand`/`ForgotPasswordCommand`/`ResetPasswordCommand` (باقي تدفق الـ Auth اللي لسه من غير اختبارات).
- الحضور التلقائي من `LiveSession` (`EndLiveSessionCommand` - نفس نقاط الحضور `AttendancePoints` المذكورة في تعليق `MarkAttendanceCommand`، لازم نتأكد إن مفيش تكرار في النقاط لو المدرس عدّل الحضور يدويًا بعد الحضور التلقائي).
- `RequestWithdrawCommand`/`ProcessWithdrawCommand` (سحب أرباح المدرس - فيها Concurrency Token زي `RefundPaymentCommand`).
- باقي اختبارات الـ Validators لباقي الأوامر (القائمة الحالية في `Validators/CommandValidatorsTests` بتغطي بس الأوامر اللي ليها اختبارات Handler مقابلة).
- مشروع اختبارات فرونت اند (Vitest + React Testing Library) - مفيش حاليًا خالص.

## ⚠️ نفس التنويه بتاع الجزء اللي فات

الاختبارات الجديدة دي (`Auth/RegisterCommandHandlerTests`، `Auth/RefreshTokenCommandHandlerTests`،
`Payments/InitiatePaymentCommandHandlerTests`، `Payments/ConfirmPaymentCommandHandlerTests`،
`Attendance/MarkAttendanceCommandHandlerTests`، `Validators/CommandValidatorsTests`) اتكتبت بنفس
الطريقة اليدوية بقراءة كود الـ Handlers/الـ Validators الفعلي، لكن **لسه ما اتشغّلتش فعليًا** هنا
كمان (نفس القيد: بيئة الكتابة مالهاش اتصال بـ .NET SDK ولا NuGet). شغّل `dotnet test` عندك محليًا
قبل ما تعتمد عليها.
