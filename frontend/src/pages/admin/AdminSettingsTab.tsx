import { type FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import clsx from "clsx";
import { MapPin, Plus, Trash2, Pencil, Wallet, Megaphone, BookOpen, Tag, Ban, CheckCircle2, Sparkles } from "lucide-react";
import {
  createAd,
  createCenter,
  createGovernorate,
  createSubject,
  deleteAd,
  deleteCenter,
  deleteGovernorate,
  deleteSubject,
  fetchAds,
  fetchAdminSubjects,
  fetchCoursesForReview,
  fetchPaymentMethodSettings,
  fetchPlatformSettings,
  updateAd,
  updateCenter,
  updateGovernorate,
  updatePaymentMethodSetting,
  updatePlatformSettings,
  updateSubject,
} from "../../lib/api/admin";
import { createCoupon, fetchCoupons, toggleCouponActive } from "../../lib/api/payments";
import { fetchCenters, fetchGovernorates, fetchGrades, type Center, type Governorate } from "../../lib/api/lookups";
import { getApiErrorMessage } from "../../lib/api/client";
import type { AdItem, PaymentMethodSetting } from "../../types/adminSettings";
import type { CourseForReview } from "../../types/admin";
import type { CouponItem, DiscountType } from "../../types/payment";
import type { Grade, Subject } from "../../types/course";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";

type SettingsSubTab = "locations" | "subjects" | "payments" | "ads" | "coupons";

const subTabs: { key: SettingsSubTab; labelKey: string; icon: typeof MapPin }[] = [
  { key: "locations", labelKey: "adminSettings.tabLocations", icon: MapPin },
  { key: "subjects", labelKey: "adminSettings.tabSubjects", icon: BookOpen },
  { key: "payments", labelKey: "adminSettings.tabPayments", icon: Wallet },
  { key: "ads", labelKey: "adminSettings.tabAds", icon: Megaphone },
  { key: "coupons", labelKey: "adminSettings.tabCoupons", icon: Tag },
];

function LocationsSettings() {
  const { t } = useTranslation();
  const [governorates, setGovernorates] = useState<Governorate[]>([]);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [centers, setCenters] = useState<Center[]>([]);
  const [isLoadingGov, setIsLoadingGov] = useState(true);
  const [isLoadingCenters, setIsLoadingCenters] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [newGovName, setNewGovName] = useState("");
  const [editingGovId, setEditingGovId] = useState<number | null>(null);
  const [editingGovName, setEditingGovName] = useState("");

  const [newCenterName, setNewCenterName] = useState("");
  const [editingCenterId, setEditingCenterId] = useState<number | null>(null);
  const [editingCenterName, setEditingCenterName] = useState("");

  const loadGovernorates = () => {
    setIsLoadingGov(true);
    fetchGovernorates()
      .then((data) => {
        setGovernorates(data);
        if (!selectedId && data.length > 0) setSelectedId(data[0].id);
      })
      .finally(() => setIsLoadingGov(false));
  };

  useEffect(loadGovernorates, []); // eslint-disable-line react-hooks/exhaustive-deps

  const loadCenters = (governorateId: number) => {
    setIsLoadingCenters(true);
    fetchCenters(governorateId)
      .then(setCenters)
      .finally(() => setIsLoadingCenters(false));
  };

  useEffect(() => {
    if (selectedId) loadCenters(selectedId);
  }, [selectedId]);

  const handleAddGovernorate = async (e: FormEvent) => {
    e.preventDefault();
    if (!newGovName.trim()) return;
    setError(null);
    try {
      await createGovernorate(newGovName.trim());
      setNewGovName("");
      loadGovernorates();
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleSaveGovernorate = async (id: number) => {
    if (!editingGovName.trim()) return;
    setError(null);
    try {
      await updateGovernorate(id, editingGovName.trim());
      setEditingGovId(null);
      loadGovernorates();
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleDeleteGovernorate = async (id: number) => {
    setError(null);
    try {
      await deleteGovernorate(id);
      if (selectedId === id) setSelectedId(null);
      loadGovernorates();
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleAddCenter = async (e: FormEvent) => {
    e.preventDefault();
    if (!newCenterName.trim() || !selectedId) return;
    setError(null);
    try {
      await createCenter(selectedId, newCenterName.trim());
      setNewCenterName("");
      loadCenters(selectedId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleSaveCenter = async (id: number) => {
    if (!editingCenterName.trim() || !selectedId) return;
    setError(null);
    try {
      await updateCenter(id, selectedId, editingCenterName.trim());
      setEditingCenterId(null);
      loadCenters(selectedId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleDeleteCenter = async (id: number) => {
    if (!selectedId) return;
    setError(null);
    try {
      await deleteCenter(id);
      loadCenters(selectedId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  return (
    <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
      {error && <p className="md:col-span-2 text-sm text-clay">{error}</p>}

      {/* المحافظات */}
      <Card className="p-5">
        <h3 className="font-display font-bold text-ink">{t("adminSettings.governorates")}</h3>
        <form onSubmit={handleAddGovernorate} className="mt-3 flex gap-2">
          <Input value={newGovName} onChange={(e) => setNewGovName(e.target.value)} placeholder={t("adminSettings.newGovernoratePlaceholder")} className="flex-1" />
          <Button type="submit" size="sm">
            <Plus className="h-4 w-4" />
          </Button>
        </form>

        <div className="mt-4 space-y-1.5">
          {isLoadingGov ? (
            <div className="flex justify-center py-6">
              <Spinner />
            </div>
          ) : (
            governorates.map((g) => (
              <div
                key={g.id}
                className={clsx(
                  "flex items-center justify-between gap-2 rounded-lg p-2.5",
                  selectedId === g.id ? "bg-marker/10" : "hover:bg-ink/5"
                )}
              >
                {editingGovId === g.id ? (
                  <div className="flex flex-1 items-center gap-2">
                    <Input value={editingGovName} onChange={(e) => setEditingGovName(e.target.value)} className="flex-1" />
                    <Button size="sm" onClick={() => handleSaveGovernorate(g.id)}>
                      {t("adminSettings.save")}
                    </Button>
                  </div>
                ) : (
                  <>
                    <button onClick={() => setSelectedId(g.id)} className="flex-1 text-start font-bold text-ink">
                      {g.name}
                    </button>
                    <button
                      onClick={() => {
                        setEditingGovId(g.id);
                        setEditingGovName(g.name);
                      }}
                      className="rounded p-1.5 text-slate hover:bg-ink/10 hover:text-ink"
                    >
                      <Pencil className="h-3.5 w-3.5" />
                    </button>
                    <button
                      onClick={() => handleDeleteGovernorate(g.id)}
                      className="rounded p-1.5 text-slate hover:bg-clay/10 hover:text-clay"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  </>
                )}
              </div>
            ))
          )}
          {!isLoadingGov && governorates.length === 0 && <p className="py-4 text-center text-sm text-slate">{t("adminSettings.noGovernorates")}</p>}
        </div>
      </Card>

      {/* المراكز */}
      <Card className="p-5">
        <h3 className="font-display font-bold text-ink">
          {t("adminSettings.centers")} {selectedId && governorates.find((g) => g.id === selectedId) && `- ${governorates.find((g) => g.id === selectedId)!.name}`}
        </h3>

        {!selectedId ? (
          <p className="mt-4 text-sm text-slate">{t("adminSettings.chooseGovernorateFirst")}</p>
        ) : (
          <>
            <form onSubmit={handleAddCenter} className="mt-3 flex gap-2">
              <Input value={newCenterName} onChange={(e) => setNewCenterName(e.target.value)} placeholder={t("adminSettings.newCenterPlaceholder")} className="flex-1" />
              <Button type="submit" size="sm">
                <Plus className="h-4 w-4" />
              </Button>
            </form>

            <div className="mt-4 space-y-1.5">
              {isLoadingCenters ? (
                <div className="flex justify-center py-6">
                  <Spinner />
                </div>
              ) : (
                centers.map((c) => (
                  <div key={c.id} className="flex items-center justify-between gap-2 rounded-lg p-2.5 hover:bg-ink/5">
                    {editingCenterId === c.id ? (
                      <div className="flex flex-1 items-center gap-2">
                        <Input value={editingCenterName} onChange={(e) => setEditingCenterName(e.target.value)} className="flex-1" />
                        <Button size="sm" onClick={() => handleSaveCenter(c.id)}>
                          {t("adminSettings.save")}
                        </Button>
                      </div>
                    ) : (
                      <>
                        <span className="flex-1 font-bold text-ink">{c.name}</span>
                        <button
                          onClick={() => {
                            setEditingCenterId(c.id);
                            setEditingCenterName(c.name);
                          }}
                          className="rounded p-1.5 text-slate hover:bg-ink/10 hover:text-ink"
                        >
                          <Pencil className="h-3.5 w-3.5" />
                        </button>
                        <button
                          onClick={() => handleDeleteCenter(c.id)}
                          className="rounded p-1.5 text-slate hover:bg-clay/10 hover:text-clay"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      </>
                    )}
                  </div>
                ))
              )}
              {!isLoadingCenters && centers.length === 0 && <p className="py-4 text-center text-sm text-slate">{t("adminSettings.noCenters")}</p>}
            </div>
          </>
        )}
      </Card>
    </div>
  );
}

function SubjectsSettings() {
  const { t } = useTranslation();
  const [grades, setGrades] = useState<Grade[]>([]);
  const [selectedGradeId, setSelectedGradeId] = useState<number | null>(null);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [isLoadingGrades, setIsLoadingGrades] = useState(true);
  const [isLoadingSubjects, setIsLoadingSubjects] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [newSubjectName, setNewSubjectName] = useState("");
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editingName, setEditingName] = useState("");

  useEffect(() => {
    fetchGrades()
      .then((data) => {
        setGrades(data);
        if (data.length > 0) setSelectedGradeId(data[0].id);
      })
      .finally(() => setIsLoadingGrades(false));
  }, []);

  const loadSubjects = (gradeId: number) => {
    setIsLoadingSubjects(true);
    fetchAdminSubjects(gradeId)
      .then(setSubjects)
      .finally(() => setIsLoadingSubjects(false));
  };

  useEffect(() => {
    if (selectedGradeId) loadSubjects(selectedGradeId);
  }, [selectedGradeId]);

  const handleAdd = async (e: FormEvent) => {
    e.preventDefault();
    if (!newSubjectName.trim() || !selectedGradeId) return;
    setError(null);
    try {
      await createSubject(newSubjectName.trim(), selectedGradeId);
      setNewSubjectName("");
      loadSubjects(selectedGradeId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleSave = async (id: number) => {
    if (!editingName.trim() || !selectedGradeId) return;
    setError(null);
    try {
      await updateSubject(id, editingName.trim(), selectedGradeId);
      setEditingId(null);
      loadSubjects(selectedGradeId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleDelete = async (id: number) => {
    if (!selectedGradeId) return;
    setError(null);
    try {
      await deleteSubject(id);
      loadSubjects(selectedGradeId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  return (
    <div className="grid grid-cols-1 gap-4 md:grid-cols-[240px_1fr]">
      {error && <p className="md:col-span-2 text-sm text-clay">{error}</p>}

      {/* الصفوف الدراسية */}
      <Card className="p-4">
        <h3 className="mb-2 font-display font-bold text-ink">{t("teacherCourses.grade")}</h3>
        {isLoadingGrades ? (
          <div className="flex justify-center py-6">
            <Spinner />
          </div>
        ) : (
          <div className="space-y-1">
            {grades.map((g) => (
              <button
                key={g.id}
                onClick={() => setSelectedGradeId(g.id)}
                className={clsx(
                  "block w-full rounded-lg p-2 text-start text-sm font-bold",
                  selectedGradeId === g.id ? "bg-marker/10 text-ink" : "text-slate hover:bg-ink/5"
                )}
              >
                {g.name}
              </button>
            ))}
          </div>
        )}
      </Card>

      {/* المواد */}
      <Card className="p-5">
        <h3 className="font-display font-bold text-ink">
          {t("adminSettings.subjects")} {selectedGradeId && grades.find((g) => g.id === selectedGradeId) && `- ${grades.find((g) => g.id === selectedGradeId)!.name}`}
        </h3>

        {!selectedGradeId ? (
          <p className="mt-4 text-sm text-slate">{t("adminSettings.chooseGradeFirst")}</p>
        ) : (
          <>
            <form onSubmit={handleAdd} className="mt-3 flex gap-2">
              <Input value={newSubjectName} onChange={(e) => setNewSubjectName(e.target.value)} placeholder={t("adminSettings.newSubjectPlaceholder")} className="flex-1" />
              <Button type="submit" size="sm">
                <Plus className="h-4 w-4" />
              </Button>
            </form>

            <div className="mt-4 space-y-1.5">
              {isLoadingSubjects ? (
                <div className="flex justify-center py-6">
                  <Spinner />
                </div>
              ) : (
                subjects.map((s) => (
                  <div key={s.id} className="flex items-center justify-between gap-2 rounded-lg p-2.5 hover:bg-ink/5">
                    {editingId === s.id ? (
                      <div className="flex flex-1 items-center gap-2">
                        <Input value={editingName} onChange={(e) => setEditingName(e.target.value)} className="flex-1" />
                        <Button size="sm" onClick={() => handleSave(s.id)}>
                          {t("adminSettings.save")}
                        </Button>
                      </div>
                    ) : (
                      <>
                        <span className="flex-1 font-bold text-ink">{s.name}</span>
                        <button
                          onClick={() => {
                            setEditingId(s.id);
                            setEditingName(s.name);
                          }}
                          className="rounded p-1.5 text-slate hover:bg-ink/10 hover:text-ink"
                        >
                          <Pencil className="h-3.5 w-3.5" />
                        </button>
                        <button
                          onClick={() => handleDelete(s.id)}
                          className="rounded p-1.5 text-slate hover:bg-clay/10 hover:text-clay"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      </>
                    )}
                  </div>
                ))
              )}
              {!isLoadingSubjects && subjects.length === 0 && <p className="py-4 text-center text-sm text-slate">{t("adminSettings.noSubjectsForGrade")}</p>}
            </div>
          </>
        )}
      </Card>
    </div>
  );
}

function PlatformSettingsForm() {
  const { t } = useTranslation();
  const [value, setValue] = useState("70");
  const [educationalContentAiEnabled, setEducationalContentAiEnabled] = useState(true);
  const [studyAssistantAiEnabled, setStudyAssistantAiEnabled] = useState(true);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [savedMessage, setSavedMessage] = useState(false);

  useEffect(() => {
    fetchPlatformSettings()
      .then((s) => {
        setValue(String(s.teacherRevenueSharePercentage));
        setEducationalContentAiEnabled(s.educationalContentAiEnabled);
        setStudyAssistantAiEnabled(s.studyAssistantAiEnabled);
      })
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  }, []);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setSavedMessage(false);

    const parsed = Number(value);
    if (Number.isNaN(parsed) || parsed < 0 || parsed > 100) {
      setError(t("adminSettings.teacherRevenueShareInvalid"));
      return;
    }

    setIsSaving(true);
    try {
      await updatePlatformSettings({
        teacherRevenueSharePercentage: parsed,
        educationalContentAiEnabled,
        studyAssistantAiEnabled,
      });
      setSavedMessage(true);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  if (isLoading) {
    return (
      <Card className="mb-4 flex justify-center p-8">
        <Spinner className="h-8 w-8" />
      </Card>
    );
  }

  return (
    <Card className="mb-4 p-5">
      <h3 className="font-display font-bold text-ink">{t("adminSettings.platformSettingsTitle")}</h3>
      <form onSubmit={handleSubmit} className="mt-3 flex flex-col gap-3 sm:flex-row sm:items-end">
        <Input
          type="number"
          min={0}
          max={100}
          step="0.1"
          label={t("adminSettings.teacherRevenueShareLabel")} name="teacherRevenueShareLabel"
          value={value}
          onChange={(e) => setValue(e.target.value)}
          className="max-w-40"
        />
        <Button type="submit" size="sm" isLoading={isSaving}>
          {t("adminSettings.save")}
        </Button>
        {savedMessage && <Badge tone="success">{t("adminSettings.saved")}</Badge>}
      </form>
      <p className="mt-2 text-xs text-slate">{t("adminSettings.teacherRevenueShareHint")}</p>
      {error && <p className="mt-2 text-sm text-clay">{error}</p>}

      <div className="mt-5 border-t border-ink/10 pt-4">
        <h4 className="flex items-center gap-1.5 font-display text-sm font-bold text-ink">
          <Sparkles className="h-4 w-4 text-marker-dark" />
          {t("adminSettings.aiFeaturesTitle")}
        </h4>
        <p className="mt-1 text-xs text-slate">{t("adminSettings.aiFeaturesHint")}</p>
        <div className="mt-3 flex flex-col gap-2">
          <label className="flex items-center gap-2 text-sm font-bold text-ink">
            <input
              type="checkbox"
              checked={educationalContentAiEnabled}
              onChange={(e) => setEducationalContentAiEnabled(e.target.checked)}
              className="h-4 w-4 rounded border-ink/30 accent-marker"
            />
            {t("adminSettings.educationalContentAiLabel")}
          </label>
          <label className="flex items-center gap-2 text-sm font-bold text-ink">
            <input
              type="checkbox"
              checked={studyAssistantAiEnabled}
              onChange={(e) => setStudyAssistantAiEnabled(e.target.checked)}
              className="h-4 w-4 rounded border-ink/30 accent-marker"
            />
            {t("adminSettings.studyAssistantAiLabel")}
          </label>
        </div>
      </div>
    </Card>
  );
}

function PaymentMethodsSettings() {
  const { t } = useTranslation();
  const [settings, setSettings] = useState<PaymentMethodSetting[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [savingMethod, setSavingMethod] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchPaymentMethodSettings()
      .then(setSettings)
      .finally(() => setIsLoading(false));
  }, []);

  const updateLocal = (method: string, patch: Partial<PaymentMethodSetting>) => {
    setSettings((prev) => prev.map((s) => (s.method === method ? { ...s, ...patch } : s)));
  };

  const handleSave = async (setting: PaymentMethodSetting) => {
    setError(null);
    setSavingMethod(setting.method);
    try {
      await updatePaymentMethodSetting(setting);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setSavingMethod(null);
    }
  };

  if (isLoading) {
    return (
      <div className="flex justify-center py-16">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="space-y-3">
      {error && <p className="text-sm text-clay">{error}</p>}
      {settings.map((s) => (
        <Card key={s.method} className="p-5">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <label className="flex items-center gap-2.5 font-display font-bold text-ink">
              <input
                type="checkbox"
                checked={s.isEnabled}
                onChange={(e) => updateLocal(s.method, { isEnabled: e.target.checked })}
                className="h-4 w-4 rounded border-ink/30 accent-marker"
              />
              {t(`paymentMethods.${s.method}`)}
            </label>
            <Badge tone={s.isEnabled ? "success" : "neutral"}>{s.isEnabled ? t("adminSettings.enabled") : t("adminSettings.disabled")}</Badge>
          </div>

          <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
            <Input
              label={t("adminSettings.displayNameOptional")} name="displayNameOptional"
              value={s.displayNameAr ?? ""}
              onChange={(e) => updateLocal(s.method, { displayNameAr: e.target.value })}
              placeholder={t(`paymentMethods.${s.method}`)}
            />
            <Input
              label={t("adminSettings.studentInstructionsOptional")} name="studentInstructionsOptional"
              value={s.instructions ?? ""}
              onChange={(e) => updateLocal(s.method, { instructions: e.target.value })}
              placeholder={t("adminSettings.instructionsPlaceholder")}
            />
          </div>

          <Button size="sm" className="mt-3" isLoading={savingMethod === s.method} onClick={() => handleSave(s)}>
            {t("adminSettings.save")}
          </Button>
        </Card>
      ))}
    </div>
  );
}

function AdFormModal({ ad, onClose, onSaved }: { ad: AdItem | null; onClose: () => void; onSaved: () => void }) {
  const { t } = useTranslation();
  const [title, setTitle] = useState(ad?.title ?? "");
  const [imageUrl, setImageUrl] = useState(ad?.imageUrl ?? "");
  const [linkUrl, setLinkUrl] = useState(ad?.linkUrl ?? "");
  const [isActive, setIsActive] = useState(ad?.isActive ?? true);
  const [displayOrder, setDisplayOrder] = useState(String(ad?.displayOrder ?? 0));
  const [startDate, setStartDate] = useState(ad?.startDate?.slice(0, 10) ?? "");
  const [endDate, setEndDate] = useState(ad?.endDate?.slice(0, 10) ?? "");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    const payload = {
      title,
      imageUrl: imageUrl || null,
      linkUrl: linkUrl || null,
      isActive,
      displayOrder: Number(displayOrder) || 0,
      startDate: startDate ? new Date(startDate).toISOString() : null,
      endDate: endDate ? new Date(endDate).toISOString() : null,
    };
    try {
      if (ad) {
        await updateAd(ad.id, payload);
      } else {
        await createAd(payload);
      }
      onSaved();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={ad ? t("adminSettings.editAd") : t("adminSettings.newAd")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input label={t("adminSettings.adTitle")} name="adTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <Input label={t("adminSettings.imageUrl")} name="imageUrl" value={imageUrl} onChange={(e) => setImageUrl(e.target.value)} placeholder="https://..." />
        <Input label={t("adminSettings.clickThroughLink")} name="clickThroughLink" value={linkUrl} onChange={(e) => setLinkUrl(e.target.value)} placeholder="https://..." />

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Input label={t("adminSettings.startDateOptional")} name="startDateOptional" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
          <Input label={t("adminSettings.endDateOptional")} name="endDateOptional" type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
        </div>

        <Input label={t("adminSettings.displayOrder")} name="displayOrder" type="number" value={displayOrder} onChange={(e) => setDisplayOrder(e.target.value)} />

        <label className="flex items-center gap-2 text-sm font-bold text-ink">
          <input
            type="checkbox"
            checked={isActive}
            onChange={(e) => setIsActive(e.target.checked)}
            className="h-4 w-4 rounded border-ink/30 accent-marker"
          />
          {t("adminSettings.activeLabel")}
        </label>

        {error && <p className="text-sm text-clay">{error}</p>}

        <Button type="submit" isLoading={isSubmitting}>
          {t("adminSettings.save")}
        </Button>
      </form>
    </Modal>
  );
}

function AdsSettings() {
  const { t } = useTranslation();
  const [ads, setAds] = useState<AdItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [modalAd, setModalAd] = useState<AdItem | null | "new">(null);
  const [error, setError] = useState<string | null>(null);

  const load = () => {
    setIsLoading(true);
    fetchAds()
      .then(setAds)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  const handleDelete = async (id: number) => {
    setError(null);
    try {
      await deleteAd(id);
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  return (
    <div>
      <div className="mb-4 flex items-center justify-between">
        <p className="text-sm text-slate">{t("adminSettings.adsDescription")}</p>
        <Button size="sm" onClick={() => setModalAd("new")}>
          <Plus className="h-4 w-4" />
          {t("adminSettings.newAd")}
        </Button>
      </div>

      {error && <p className="mb-3 text-sm text-clay">{error}</p>}

      {isLoading ? (
        <div className="flex justify-center py-16">
          <Spinner className="h-8 w-8" />
        </div>
      ) : ads.length === 0 ? (
        <Card className="p-10 text-center">
          <Megaphone className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("adminSettings.noAdsYet")}</p>
        </Card>
      ) : (
        <div className="space-y-2">
          {ads.map((ad) => (
            <Card key={ad.id} className="flex flex-wrap items-center justify-between gap-4 p-4">
              <div className="flex min-w-0 items-center gap-3">
                {ad.imageUrl && (
                  <img src={ad.imageUrl} alt={ad.title} className="h-12 w-20 shrink-0 rounded-lg object-cover" />
                )}
                <div className="min-w-0">
                  <p className="truncate font-bold text-ink">{ad.title}</p>
                  <p className="text-xs text-slate">{t("adminSettings.orderLabel", { order: ad.displayOrder })}</p>
                </div>
              </div>
              <div className="flex shrink-0 items-center gap-2">
                <Badge tone={ad.isActive ? "success" : "neutral"}>{ad.isActive ? t("adminSettings.activeLabel") : t("adminSettings.stopped")}</Badge>
                <Button size="sm" variant="ghost" onClick={() => setModalAd(ad)}>
                  <Pencil className="h-4 w-4" />
                </Button>
                <Button size="sm" variant="danger" onClick={() => handleDelete(ad.id)}>
                  <Trash2 className="h-4 w-4" />
                </Button>
              </div>
            </Card>
          ))}
        </div>
      )}

      {modalAd && (
        <AdFormModal
          ad={modalAd === "new" ? null : modalAd}
          onClose={() => setModalAd(null)}
          onSaved={load}
        />
      )}
    </div>
  );
}

function CouponFormModal({ courses, onClose, onSaved }: { courses: CourseForReview[]; onClose: () => void; onSaved: () => void }) {
  const { t } = useTranslation();
  const [code, setCode] = useState("");
  const [discountType, setDiscountType] = useState<DiscountType>("Percentage");
  const [discountValue, setDiscountValue] = useState("");
  const [courseId, setCourseId] = useState("");
  const [maxUsage, setMaxUsage] = useState("");
  const [expiryDate, setExpiryDate] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await createCoupon({
        code: code.trim().toUpperCase(),
        discountType,
        discountValue: Number(discountValue),
        courseId: courseId ? Number(courseId) : null,
        maxUsage: maxUsage ? Number(maxUsage) : null,
        expiryDate: expiryDate ? new Date(expiryDate).toISOString() : null,
      });
      onSaved();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={t("adminSettings.newCoupon")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input
          label={t("adminSettings.code")} name="code"
          value={code}
          onChange={(e) => setCode(e.target.value)}
          placeholder={t("adminSettings.codePlaceholder")}
          required
        />

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Select label={t("adminSettings.discountType")} name="discountType" value={discountType} onChange={(e) => setDiscountType(e.target.value as DiscountType)}>
            <option value="Percentage">{t("adminSettings.percentage")}</option>
            <option value="Fixed">{t("adminSettings.fixedAmount")}</option>
          </Select>
          <Input
            label={discountType === "Percentage" ? t("adminSettings.discountValuePercent") : t("adminSettings.discountValueAmount")} name="discountValuePercent"
            type="number"
            min={1}
            max={discountType === "Percentage" ? 100 : undefined}
            step="0.01"
            value={discountValue}
            onChange={(e) => setDiscountValue(e.target.value)}
            required
          />
        </div>

        <Select label={t("adminSettings.limitToCourseOptional")} name="limitToCourseOptional" value={courseId} onChange={(e) => setCourseId(e.target.value)}>
          <option value="">{t("adminSettings.allCoursesOption")}</option>
          {courses.map((c) => (
            <option key={c.id} value={c.id}>
              {c.title}
            </option>
          ))}
        </Select>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Input
            label={t("adminSettings.maxUsageOptional")} name="maxUsageOptional"
            type="number"
            min={1}
            value={maxUsage}
            onChange={(e) => setMaxUsage(e.target.value)}
          />
          <Input label={t("adminSettings.expiryDateOptional")} name="expiryDateOptional" type="date" value={expiryDate} onChange={(e) => setExpiryDate(e.target.value)} />
        </div>

        {error && <p className="text-sm text-clay">{error}</p>}

        <Button type="submit" isLoading={isSubmitting}>
          {t("adminSettings.save")}
        </Button>
      </form>
    </Modal>
  );
}

function CouponsSettings() {
  const { t, i18n } = useTranslation();
  const [coupons, setCoupons] = useState<CouponItem[]>([]);
  const [courses, setCourses] = useState<CourseForReview[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [showModal, setShowModal] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = () => {
    setIsLoading(true);
    setError(null);
    Promise.all([fetchCoupons(), fetchCoursesForReview()])
      .then(([couponsData, coursesData]) => {
        setCoupons(couponsData);
        setCourses(coursesData);
      })
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  const handleToggle = async (coupon: CouponItem) => {
    setError(null);
    try {
      await toggleCouponActive(coupon.id, !coupon.isActive);
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  return (
    <div>
      <div className="mb-4 flex items-center justify-between">
        <p className="text-sm text-slate">{t("adminSettings.couponsDescription")}</p>
        <Button size="sm" onClick={() => setShowModal(true)}>
          <Plus className="h-4 w-4" />
          {t("adminSettings.newCoupon")}
        </Button>
      </div>

      {error && <p className="mb-3 text-sm text-clay">{error}</p>}

      {isLoading ? (
        <div className="flex justify-center py-16">
          <Spinner className="h-8 w-8" />
        </div>
      ) : coupons.length === 0 ? (
        <Card className="p-10 text-center">
          <Tag className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("adminSettings.noCouponsYet")}</p>
        </Card>
      ) : (
        <div className="space-y-2">
          {coupons.map((c) => (
            <Card key={c.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div>
                <div className="flex items-center gap-2">
                  <p className="font-display font-bold text-ink">{c.code}</p>
                  <Badge tone={c.isActive ? "success" : "neutral"}>{c.isActive ? t("adminSettings.activeLabel") : t("adminSettings.stopped")}</Badge>
                </div>
                <p className="mt-1 text-sm text-slate">
                  {c.discountType === "Percentage"
                    ? t("adminSettings.discountPercentLabel", { value: c.discountValue })
                    : t("adminSettings.discountAmountLabel", { value: c.discountValue })}
                  {" · "}
                  {c.courseTitle ?? t("adminSettings.allCoursesOption")}
                  {" · "}
                  {c.maxUsage
                    ? t("adminSettings.usedCountOfMax", { count: c.usedCount, max: c.maxUsage })
                    : t("adminSettings.usedCountSimple", { count: c.usedCount })}
                  {c.expiryDate &&
                    ` · ${t("adminSettings.expiresOn", { date: new Date(c.expiryDate).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US") })}`}
                </p>
              </div>
              <Button size="sm" variant={c.isActive ? "ghost" : "primary"} onClick={() => handleToggle(c)}>
                {c.isActive ? <Ban className="h-4 w-4" /> : <CheckCircle2 className="h-4 w-4" />}
                {c.isActive ? t("adminSettings.disable") : t("adminSettings.enable")}
              </Button>
            </Card>
          ))}
        </div>
      )}

      {showModal && <CouponFormModal courses={courses} onClose={() => setShowModal(false)} onSaved={load} />}
    </div>
  );
}

export function AdminSettingsTab() {
  const { t } = useTranslation();
  const [subTab, setSubTab] = useState<SettingsSubTab>("locations");

  return (
    <div>
      <div className="mb-5 flex gap-2 overflow-x-auto pb-1">
        {subTabs.map((tabItem) => (
          <button
            key={tabItem.key}
            onClick={() => setSubTab(tabItem.key)}
            className={clsx(
              "flex shrink-0 items-center gap-2 whitespace-nowrap rounded-full px-4 py-2 text-sm font-bold transition-colors",
              subTab === tabItem.key ? "bg-ink text-paper" : "bg-ink/5 text-ink hover:bg-ink/10"
            )}
          >
            <tabItem.icon className="h-4 w-4" />
            {t(tabItem.labelKey)}
          </button>
        ))}
      </div>

      {subTab === "locations" && <LocationsSettings />}
      {subTab === "subjects" && <SubjectsSettings />}
      {subTab === "payments" && (
        <>
          <PlatformSettingsForm />
          <PaymentMethodsSettings />
        </>
      )}
      {subTab === "ads" && <AdsSettings />}
      {subTab === "coupons" && <CouponsSettings />}
    </div>
  );
}
