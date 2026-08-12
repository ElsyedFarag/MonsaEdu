import { lazy, Suspense } from "react";
import { BrowserRouter, Route, Routes } from "react-router-dom";
import { AuthProvider } from "./lib/auth/AuthContext";
import { WishlistProvider } from "./lib/wishlist/WishlistContext";
import { ThemeProvider } from "./lib/theme/ThemeContext";
import { LanguageProvider } from "./lib/i18n/LanguageContext";
import { ProtectedRoute } from "./routes/ProtectedRoute";
import { PublicLayout } from "./layouts/PublicLayout";
import { DashboardLayout } from "./layouts/DashboardLayout";

// كل صفحات الراوتس بتتحمّل Lazy (code-splitting لكل صفحة على حدة) بدل ما تتحمّل كلها
// في ملف JS واحد ضخم من أول تحميل - ده بيقلل حجم أول تحميل للصفحة الرئيسية بشكل كبير.
// الـ Layouts والـ Providers (اللي محتاجة تكون جاهزة فورًا) لسه بتتحمّل عادي (eager).
const HomePage = lazy(() => import("./pages/public/HomePage").then(m => ({ default: m.HomePage })));
const CourseDetailsPage = lazy(() => import("./pages/public/CourseDetailsPage").then(m => ({ default: m.CourseDetailsPage })));
const TeacherProfilePage = lazy(() => import("./pages/public/TeacherProfilePage").then(m => ({ default: m.TeacherProfilePage })));
const CertificateVerifyPage = lazy(() => import("./pages/public/CertificateVerifyPage").then(m => ({ default: m.CertificateVerifyPage })));
const PrivacyPolicyPage = lazy(() => import("./pages/public/PrivacyPolicyPage").then(m => ({ default: m.PrivacyPolicyPage })));
const TermsPage = lazy(() => import("./pages/public/TermsPage").then(m => ({ default: m.TermsPage })));
const LoginPage = lazy(() => import("./pages/public/LoginPage").then(m => ({ default: m.LoginPage })));
const RegisterPage = lazy(() => import("./pages/public/RegisterPage").then(m => ({ default: m.RegisterPage })));
const ForgotPasswordPage = lazy(() => import("./pages/public/ForgotPasswordPage").then(m => ({ default: m.ForgotPasswordPage })));
const ResetPasswordPage = lazy(() => import("./pages/public/ResetPasswordPage").then(m => ({ default: m.ResetPasswordPage })));
const DashboardHomePage = lazy(() => import("./pages/dashboard/DashboardHomePage").then(m => ({ default: m.DashboardHomePage })));
const MyCoursesPage = lazy(() => import("./pages/student/MyCoursesPage").then(m => ({ default: m.MyCoursesPage })));
const MyWishlistPage = lazy(() => import("./pages/student/MyWishlistPage").then(m => ({ default: m.MyWishlistPage })));
const MyReferralsPage = lazy(() => import("./pages/student/MyReferralsPage").then(m => ({ default: m.MyReferralsPage })));
const MyCertificatesPage = lazy(() => import("./pages/student/MyCertificatesPage").then(m => ({ default: m.MyCertificatesPage })));
const GamificationPage = lazy(() => import("./pages/student/GamificationPage").then(m => ({ default: m.GamificationPage })));
const MyAttendancePage = lazy(() => import("./pages/student/MyAttendancePage").then(m => ({ default: m.MyAttendancePage })));
const MyAnalyticsPage = lazy(() => import("./pages/student/MyAnalyticsPage").then(m => ({ default: m.MyAnalyticsPage })));
const StudyAssistantPage = lazy(() => import("./pages/student/StudyAssistantPage").then(m => ({ default: m.StudyAssistantPage })));
const MyPaymentsPage = lazy(() => import("./pages/student/MyPaymentsPage").then(m => ({ default: m.MyPaymentsPage })));
const CourseExamsPage = lazy(() => import("./pages/student/CourseExamsPage").then(m => ({ default: m.CourseExamsPage })));
const CourseAssignmentsPage = lazy(() => import("./pages/student/CourseAssignmentsPage").then(m => ({ default: m.CourseAssignmentsPage })));
const CourseDiscussionPage = lazy(() => import("./pages/student/CourseDiscussionPage").then(m => ({ default: m.CourseDiscussionPage })));
const CourseLiveSessionsPage = lazy(() => import("./pages/student/CourseLiveSessionsPage").then(m => ({ default: m.CourseLiveSessionsPage })));
const CourseLessonsPage = lazy(() => import("./pages/student/CourseLessonsPage").then(m => ({ default: m.CourseLessonsPage })));
const LessonWatchPage = lazy(() => import("./pages/student/LessonWatchPage").then(m => ({ default: m.LessonWatchPage })));
const ExamTakingPage = lazy(() => import("./pages/student/ExamTakingPage").then(m => ({ default: m.ExamTakingPage })));
const ExamResultPage = lazy(() => import("./pages/student/ExamResultPage").then(m => ({ default: m.ExamResultPage })));
const TeacherCoursesPage = lazy(() => import("./pages/teacher/TeacherCoursesPage").then(m => ({ default: m.TeacherCoursesPage })));
const CourseManagePage = lazy(() => import("./pages/teacher/CourseManagePage").then(m => ({ default: m.CourseManagePage })));
const CreateExamPage = lazy(() => import("./pages/teacher/CreateExamPage").then(m => ({ default: m.CreateExamPage })));
const MyStudentsPage = lazy(() => import("./pages/parent/MyStudentsPage").then(m => ({ default: m.MyStudentsPage })));
const AdminDashboardPage = lazy(() => import("./pages/admin/AdminDashboardPage").then(m => ({ default: m.AdminDashboardPage })));
const CheckoutPage = lazy(() => import("./pages/student/CheckoutPage").then(m => ({ default: m.CheckoutPage })));
const CheckoutReturnPage = lazy(() => import("./pages/student/CheckoutReturnPage").then(m => ({ default: m.CheckoutReturnPage })));
const ExamGradingListPage = lazy(() => import("./pages/teacher/ExamGradingListPage").then(m => ({ default: m.ExamGradingListPage })));
const GradeAttemptPage = lazy(() => import("./pages/teacher/GradeAttemptPage").then(m => ({ default: m.GradeAttemptPage })));
const AssignmentSubmissionsPage = lazy(() => import("./pages/teacher/AssignmentSubmissionsPage").then(m => ({ default: m.AssignmentSubmissionsPage })));
const MessagesPage = lazy(() => import("./pages/dashboard/MessagesPage").then(m => ({ default: m.MessagesPage })));
const ProfilePage = lazy(() => import("./pages/dashboard/ProfilePage").then(m => ({ default: m.ProfilePage })));
const NotificationsPage = lazy(() => import("./pages/dashboard/NotificationsPage").then(m => ({ default: m.NotificationsPage })));
const TeacherReviewsPage = lazy(() => import("./pages/teacher/TeacherReviewsPage").then(m => ({ default: m.TeacherReviewsPage })));
const EarningsPage = lazy(() => import("./pages/teacher/EarningsPage").then(m => ({ default: m.EarningsPage })));
const QuestionBankPage = lazy(() => import("./pages/teacher/QuestionBankPage").then(m => ({ default: m.QuestionBankPage })));
const CourseAnalyticsPage = lazy(() => import("./pages/teacher/CourseAnalyticsPage").then(m => ({ default: m.CourseAnalyticsPage })));
const NotFoundPage = lazy(() => import("./pages/NotFoundPage").then(m => ({ default: m.NotFoundPage })));

function RouteLoadingFallback() {
  return (
    <div className="flex items-center justify-center min-h-[40vh]">
      <div className="h-8 w-8 animate-spin rounded-full border-2 border-indigo-500 border-t-transparent" />
    </div>
  );
}

export default function App() {
  return (
    <BrowserRouter>
      <LanguageProvider>
      <ThemeProvider>
        <AuthProvider>
        <WishlistProvider>
          <Suspense fallback={<RouteLoadingFallback />}>
          <Routes>
          <Route element={<PublicLayout />}>
            <Route path="/" element={<HomePage />} />
            <Route path="/courses/:id" element={<CourseDetailsPage />} />
            <Route path="/teachers/:teacherId" element={<TeacherProfilePage />} />
            <Route path="/certificates/:id" element={<CertificateVerifyPage />} />
            <Route path="/privacy-policy" element={<PrivacyPolicyPage />} />
            <Route path="/terms" element={<TermsPage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/forgot-password" element={<ForgotPasswordPage />} />
            <Route path="/reset-password" element={<ResetPasswordPage />} />
          </Route>

          <Route element={<ProtectedRoute />}>
            <Route element={<DashboardLayout />}>
              <Route path="/dashboard" element={<DashboardHomePage />} />
              <Route path="/dashboard/my-courses" element={<MyCoursesPage />} />
              <Route path="/dashboard/wishlist" element={<MyWishlistPage />} />
              <Route path="/dashboard/referrals" element={<MyReferralsPage />} />
              <Route path="/dashboard/certificates" element={<MyCertificatesPage />} />
              <Route path="/dashboard/gamification" element={<GamificationPage />} />
              <Route path="/dashboard/attendance" element={<MyAttendancePage />} />
              <Route path="/dashboard/analytics" element={<MyAnalyticsPage />} />
              <Route path="/dashboard/study-assistant" element={<StudyAssistantPage />} />
              <Route path="/dashboard/my-payments" element={<MyPaymentsPage />} />
              <Route path="/dashboard/my-courses/:courseId/exams" element={<CourseExamsPage />} />
              <Route path="/dashboard/my-courses/:courseId/assignments" element={<CourseAssignmentsPage />} />
              <Route path="/dashboard/my-courses/:courseId/discussion" element={<CourseDiscussionPage />} />
              <Route path="/dashboard/my-courses/:courseId/live" element={<CourseLiveSessionsPage />} />
              <Route path="/dashboard/my-courses/:courseId/lessons" element={<CourseLessonsPage />} />
              <Route path="/dashboard/lessons/:lessonId/watch" element={<LessonWatchPage />} />
              <Route path="/dashboard/exams/:examId/take" element={<ExamTakingPage />} />
              <Route path="/dashboard/attempts/:attemptId/result" element={<ExamResultPage />} />
              <Route path="/dashboard/courses" element={<TeacherCoursesPage />} />
              <Route path="/dashboard/courses/:courseId/manage" element={<CourseManagePage />} />
              <Route path="/dashboard/courses/:courseId/exams/new" element={<CreateExamPage />} />
              <Route path="/dashboard/courses/:courseId/analytics" element={<CourseAnalyticsPage />} />
              <Route path="/dashboard/students" element={<MyStudentsPage />} />
              <Route path="/dashboard/admin" element={<AdminDashboardPage />} />
              <Route path="/dashboard/checkout/:courseId" element={<CheckoutPage />} />
              <Route path="/dashboard/checkout/return" element={<CheckoutReturnPage />} />
              <Route path="/dashboard/exams/:examId/grading" element={<ExamGradingListPage />} />
              <Route path="/dashboard/attempts/:attemptId/grade" element={<GradeAttemptPage />} />
              <Route path="/dashboard/assignments/:assignmentId/submissions" element={<AssignmentSubmissionsPage />} />
              <Route path="/dashboard/messages" element={<MessagesPage />} />
              <Route path="/dashboard/notifications" element={<NotificationsPage />} />
              <Route path="/dashboard/profile" element={<ProfilePage />} />
              <Route path="/dashboard/reviews" element={<TeacherReviewsPage />} />
              <Route path="/dashboard/earnings" element={<EarningsPage />} />
              <Route path="/dashboard/question-bank" element={<QuestionBankPage />} />
            </Route>
          </Route>

          <Route path="*" element={<NotFoundPage />} />
        </Routes>
        </Suspense>
        </WishlistProvider>
      </AuthProvider>
      </ThemeProvider>
      </LanguageProvider>
    </BrowserRouter>
  );
}
