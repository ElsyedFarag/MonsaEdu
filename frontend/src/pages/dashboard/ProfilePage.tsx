import { type FormEvent, useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { User, Camera, ShieldCheck, ShieldAlert, KeyRound, Trash2, Monitor, Smartphone, Lock } from "lucide-react";
import {
  fetchMyProfile,
  updateProfile,
  changePassword,
  deleteMyAccount,
  fetchMySessions,
  revokeSession,
  fetchTwoFactorStatus,
  enableTwoFactor,
  disableTwoFactor,
} from "../../lib/api/auth";
import type { UserSession } from "../../lib/api/auth";
import type { TwoFactorStatus } from "../../lib/auth/types";
import { uploadFile } from "../../lib/api/files";
import { getApiErrorMessage } from "../../lib/api/client";
import type { MyProfile } from "../../lib/api/auth";
import { useAuth } from "../../lib/auth/useAuth";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Spinner } from "../../components/ui/Spinner";

// تبسيط سريع لسلسلة الـ User-Agent الخام لاسم مقروء - مش تحليل دقيق، بس كافي لمساعدة المستخدم
// يتعرف على جهازه (مثلاً "Chrome - Windows") بدل ما يشوف نص تقني طويل
function describeDevice(deviceInfo: string | null): { label: string; isMobile: boolean } {
  if (!deviceInfo) return { label: "", isMobile: false };
  const isMobile = /Mobile|Android|iPhone/i.test(deviceInfo);
  const browser = /Edg\//.test(deviceInfo)
    ? "Edge"
    : /Chrome\//.test(deviceInfo)
      ? "Chrome"
      : /Firefox\//.test(deviceInfo)
        ? "Firefox"
        : /Safari\//.test(deviceInfo)
          ? "Safari"
          : null;
  const os = /Windows/.test(deviceInfo)
    ? "Windows"
    : /Mac OS/.test(deviceInfo)
      ? "macOS"
      : /Android/.test(deviceInfo)
        ? "Android"
        : /iPhone|iPad/.test(deviceInfo)
          ? "iOS"
          : /Linux/.test(deviceInfo)
            ? "Linux"
            : null;

  const parts = [browser, os].filter(Boolean);
  return { label: parts.length > 0 ? parts.join(" - ") : deviceInfo.slice(0, 60), isMobile };
}

function ProfileInfoCard({ profile, onSaved }: { profile: MyProfile; onSaved: (p: MyProfile) => void }) {
  const { t } = useTranslation();
  const [fullName, setFullName] = useState(profile.fullName);
  const [avatarUrl, setAvatarUrl] = useState(profile.profileImageUrl);
  const [isUploading, setIsUploading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const handleFileChange = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setError(null);
    setIsUploading(true);
    try {
      const url = await uploadFile("profile-image", file);
      setAvatarUrl(url);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsUploading(false);
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccessMessage(null);
    setIsSaving(true);
    try {
      await updateProfile({ fullName: fullName.trim(), profileImageUrl: avatarUrl });
      onSaved({ ...profile, fullName: fullName.trim(), profileImageUrl: avatarUrl });
      setSuccessMessage(t("profile.savedSuccess"));
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <Card className="p-6">
      <h2 className="font-display text-lg font-bold text-ink">{t("profile.personalInfo")}</h2>

      <form onSubmit={handleSubmit} className="mt-5 space-y-5">
        <div className="flex items-center gap-4">
          <button
            type="button"
            onClick={() => fileInputRef.current?.click()}
            className="group relative h-20 w-20 shrink-0 overflow-hidden rounded-full bg-ink/5"
          >
            {avatarUrl ? (
              <img src={avatarUrl} alt={fullName} className="h-full w-full object-cover" />
            ) : (
              <User className="h-full w-full p-5 text-slate/40" />
            )}
            <span className="absolute inset-0 flex items-center justify-center bg-ink/40 opacity-0 transition-opacity group-hover:opacity-100">
              {isUploading ? <Spinner className="h-5 w-5 text-white" /> : <Camera className="h-5 w-5 text-white" />}
            </span>
          </button>
          <input ref={fileInputRef} type="file" accept="image/*" className="hidden" onChange={handleFileChange} />
          <div>
            <p className="font-bold text-ink">{t("profile.avatarLabel")}</p>
            <p className="text-sm text-slate">{t("profile.avatarHint")}</p>
          </div>
        </div>

        <Input label={t("profile.fullName")} name="fullName" value={fullName} onChange={(e) => setFullName(e.target.value)} required />

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div>
            <p className="mb-1.5 text-sm font-bold text-ink">{t("profile.email")}</p>
            <div className="flex items-center gap-2 rounded-lg bg-ink/5 px-3 py-2.5 text-sm text-slate">
              <span className="flex-1 truncate">{profile.email ?? t("common.notAvailable")}</span>
              {profile.email && (
                <Badge tone={profile.isEmailVerified ? "success" : "warning"}>
                  {profile.isEmailVerified ? t("common.verified") : t("common.notVerified")}
                </Badge>
              )}
            </div>
          </div>
          <div>
            <p className="mb-1.5 text-sm font-bold text-ink">{t("profile.phone")}</p>
            <div className="flex items-center gap-2 rounded-lg bg-ink/5 px-3 py-2.5 text-sm text-slate">
              <span className="flex-1 truncate">{profile.phone ?? t("common.notAvailable")}</span>
              {profile.phone && (
                <Badge tone={profile.isPhoneVerified ? "success" : "warning"}>
                  {profile.isPhoneVerified ? t("common.verified") : t("common.notVerified")}
                </Badge>
              )}
            </div>
          </div>
        </div>

        {error && <p className="rounded-lg bg-clay-light px-4 py-2.5 text-sm font-bold text-clay">{error}</p>}
        {successMessage && (
          <p className="rounded-lg bg-pine-light px-4 py-2.5 text-sm font-bold text-pine">{successMessage}</p>
        )}

        <Button type="submit" isLoading={isSaving}>
          {t("profile.saveChanges")}
        </Button>
      </form>
    </Card>
  );
}

function ChangePasswordCard() {
  const { t } = useTranslation();
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccessMessage(null);
    setIsSubmitting(true);
    try {
      await changePassword({ currentPassword, newPassword });
      setSuccessMessage(t("profile.passwordChangedSuccess"));
      setCurrentPassword("");
      setNewPassword("");
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Card className="mt-6 p-6">
      <h2 className="font-display text-lg font-bold text-ink">{t("profile.changePassword")}</h2>

      <form onSubmit={handleSubmit} className="mt-5 space-y-4">
        {error && <p className="rounded-lg bg-clay-light px-4 py-2.5 text-sm font-bold text-clay">{error}</p>}
        {successMessage && (
          <p className="rounded-lg bg-pine-light px-4 py-2.5 text-sm font-bold text-pine">{successMessage}</p>
        )}

        <Input
          label={t("profile.currentPassword")} name="currentPassword"
          type="password"
          value={currentPassword}
          onChange={(e) => setCurrentPassword(e.target.value)}
          required
          autoComplete="current-password"
        />
        <Input
          label={t("profile.newPassword")} name="newPassword"
          type="password"
          value={newPassword}
          onChange={(e) => setNewPassword(e.target.value)}
          required
          minLength={8}
          autoComplete="new-password"
        />

        <Button type="submit" isLoading={isSubmitting} variant="ghost">
          <KeyRound className="h-4 w-4" />
          {t("profile.updatePassword")}
        </Button>
      </form>
    </Card>
  );
}

function TwoFactorCard() {
  const { t } = useTranslation();
  const [status, setStatus] = useState<TwoFactorStatus | null>(null);
  const [isToggling, setIsToggling] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchTwoFactorStatus().then(setStatus);
  }, []);

  const handleToggle = async () => {
    if (!status || status.isMandatory) return;
    setError(null);
    setIsToggling(true);
    try {
      if (status.isEnabled) {
        await disableTwoFactor();
      } else {
        await enableTwoFactor();
      }
      setStatus({ ...status, isEnabled: !status.isEnabled });
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsToggling(false);
    }
  };

  if (!status) return null;

  return (
    <Card className="mt-6 p-6">
      <div className="flex items-center gap-2">
        <Lock className="h-4 w-4 text-ink" />
        <h2 className="font-bold text-ink">{t("profile.twoFactor.title")}</h2>
      </div>
      <p className="mt-1 text-sm text-slate">{t("profile.twoFactor.description")}</p>

      <div className="mt-4 flex items-center justify-between gap-4 rounded-lg border border-ink/10 p-3">
        <div className="flex items-center gap-2">
          {status.isEnabled ? (
            <Badge tone="success">{t("profile.twoFactor.enabled")}</Badge>
          ) : (
            <Badge tone="neutral">{t("profile.twoFactor.disabled")}</Badge>
          )}
          {status.isMandatory && <Badge tone="warning">{t("profile.twoFactor.mandatory")}</Badge>}
        </div>

        {!status.isMandatory && (
          <Button size="sm" variant="ghost" isLoading={isToggling} onClick={handleToggle}>
            {status.isEnabled ? t("profile.twoFactor.disableButton") : t("profile.twoFactor.enableButton")}
          </Button>
        )}
      </div>

      {status.isMandatory && <p className="mt-2 text-xs text-slate">{t("profile.twoFactor.mandatoryHint")}</p>}
      {error && <p className="mt-2 text-sm text-clay">{error}</p>}
    </Card>
  );
}

function SessionsCard() {
  const { t, i18n } = useTranslation();
  const [sessions, setSessions] = useState<UserSession[] | null>(null);
  const [revokingId, setRevokingId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchMySessions().then(setSessions);
  }, []);

  const handleRevoke = async (sessionId: string) => {
    setRevokingId(sessionId);
    setError(null);
    try {
      await revokeSession(sessionId);
      setSessions((prev) => prev?.filter((s) => s.sessionId !== sessionId) ?? null);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setRevokingId(null);
    }
  };

  if (!sessions) return null;

  return (
    <Card className="mt-6 p-6">
      <h2 className="mb-1 font-bold text-ink">{t("profile.sessionsTitle")}</h2>
      <p className="mb-4 text-sm text-slate">{t("profile.sessionsSubtitle")}</p>

      {error && <p className="mb-3 text-sm text-clay">{error}</p>}

      {sessions.length === 0 ? (
        <p className="text-sm text-slate">{t("profile.sessionsEmpty")}</p>
      ) : (
        <div className="space-y-2">
          {sessions.map((session) => {
            const { label, isMobile } = describeDevice(session.deviceInfo);
            const DeviceIcon = isMobile ? Smartphone : Monitor;
            return (
              <div key={session.sessionId} className="flex items-center justify-between gap-3 rounded-lg border border-ink/10 p-3">
                <div className="flex items-center gap-3">
                  <DeviceIcon className="h-5 w-5 shrink-0 text-slate" />
                  <div>
                    <div className="flex items-center gap-2">
                      <p className="text-sm font-bold text-ink">{label || t("profile.sessionUnknownDevice")}</p>
                      {session.isCurrentSession && (
                        <Badge tone="success">{t("profile.sessionCurrentDevice")}</Badge>
                      )}
                    </div>
                    <p className="text-xs text-slate">
                      {t("profile.sessionLastActive", {
                        date: new Date(session.lastActiveAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US", {
                          year: "numeric",
                          month: "short",
                          day: "numeric",
                          hour: "2-digit",
                          minute: "2-digit",
                        }),
                      })}
                      {session.ipAddress && ` · ${session.ipAddress}`}
                    </p>
                  </div>
                </div>
                {!session.isCurrentSession && (
                  <Button
                    size="sm"
                    variant="ghost"
                    isLoading={revokingId === session.sessionId}
                    onClick={() => handleRevoke(session.sessionId)}
                  >
                    {t("profile.sessionRevoke")}
                  </Button>
                )}
              </div>
            );
          })}
        </div>
      )}
    </Card>
  );
}

function DeleteAccountCard() {
  const { t } = useTranslation();
  const { logout } = useAuth();
  const [isExpanded, setIsExpanded] = useState(false);
  const [password, setPassword] = useState("");
  const [confirmText, setConfirmText] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);

  const handleDelete = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    if (confirmText !== "DELETE") {
      setError(t("profile.deleteAccountConfirmMismatch"));
      return;
    }
    setIsDeleting(true);
    try {
      await deleteMyAccount(password);
      logout();
    } catch (err) {
      setError(getApiErrorMessage(err));
      setIsDeleting(false);
    }
  };

  return (
    <Card className="mt-6 border-clay/30 p-6">
      <div className="mb-2 flex items-center gap-2">
        <Trash2 className="h-4 w-4 text-clay" />
        <h2 className="font-bold text-clay">{t("profile.dangerZoneTitle")}</h2>
      </div>
      <p className="mb-4 text-sm text-slate">{t("profile.deleteAccountWarning")}</p>

      {!isExpanded ? (
        <Button variant="ghost" onClick={() => setIsExpanded(true)}>
          <Trash2 className="h-4 w-4" />
          {t("profile.deleteAccountButton")}
        </Button>
      ) : (
        <form onSubmit={handleDelete} className="space-y-4">
          <Input
            label={t("profile.deleteAccountPasswordLabel")} name="deleteAccountPasswordLabel"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
          />
          <Input
            label={t("profile.deleteAccountConfirmPrompt")} name="deleteAccountConfirmPrompt"
            value={confirmText}
            onChange={(e) => setConfirmText(e.target.value)}
          />
          {error && <p className="text-sm text-clay">{error}</p>}
          <Button type="submit" variant="danger" isLoading={isDeleting}>
            <Trash2 className="h-4 w-4" />
            {t("profile.deleteAccountConfirmButton")}
          </Button>
        </form>
      )}
    </Card>
  );
}

export function ProfilePage() {
  const { t } = useTranslation();
  const [profile, setProfile] = useState<MyProfile | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchMyProfile()
      .then(setProfile)
      .finally(() => setIsLoading(false));
  }, []);

  if (isLoading || !profile) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-2xl">
      <div className="mb-6">
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("profile.title")}</h1>
        <div className="mt-2 flex flex-wrap gap-2">
          {profile.roles.map((r) => (
            <Badge key={r} tone="neutral">
              {t(`roles.${r}`, r)}
            </Badge>
          ))}
          {profile.isEmailVerified || profile.isPhoneVerified ? (
            <Badge tone="success">
              <ShieldCheck className="ml-1 h-3.5 w-3.5" />
              {t("profile.verifiedAccount")}
            </Badge>
          ) : (
            <Badge tone="warning">
              <ShieldAlert className="ml-1 h-3.5 w-3.5" />
              {t("profile.unverifiedAccount")}
            </Badge>
          )}
        </div>
      </div>

      <ProfileInfoCard profile={profile} onSaved={setProfile} />
      <ChangePasswordCard />
      <TwoFactorCard />
      <SessionsCard />
      <DeleteAccountCard />
    </div>
  );
}
