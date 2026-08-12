import { useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { UploadCloud, CheckCircle2, Loader2 } from "lucide-react";
import { uploadFile, type UploadPurpose } from "../lib/api/files";
import { getApiErrorMessage } from "../lib/api/client";

interface FileUploadFieldProps {
  label: string;
  purpose: UploadPurpose;
  accept: string;
  value: string;
  onChange: (url: string) => void;
}

export function FileUploadField({ label, purpose, accept, value, onChange }: FileUploadFieldProps) {
  const { t } = useTranslation();
  const inputRef = useRef<HTMLInputElement>(null);
  const [progress, setProgress] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const handleFileSelected = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    setError(null);
    setProgress(0);
    try {
      const url = await uploadFile(purpose, file, setProgress);
      onChange(url);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setProgress(null);
      if (inputRef.current) inputRef.current.value = "";
    }
  };

  return (
    <div className="flex flex-col gap-1.5">
      <span className="text-sm font-bold text-ink">{label}</span>

      <input ref={inputRef} type="file" accept={accept} onChange={handleFileSelected} className="hidden" id={`upload-${purpose}`} />

      <div className="flex items-center gap-3">
        <label
          htmlFor={`upload-${purpose}`}
          className="flex cursor-pointer items-center gap-2 rounded-lg border border-ink/15 bg-surface px-4 py-2.5 text-sm font-bold text-ink hover:bg-ink/5"
        >
          {progress !== null ? <Loader2 className="h-4 w-4 animate-spin" /> : <UploadCloud className="h-4 w-4" />}
          {progress !== null ? t("fileUpload.uploading", { progress }) : t("fileUpload.chooseFile")}
        </label>

        {value && progress === null && (
          <span className="flex items-center gap-1.5 text-sm text-pine">
            <CheckCircle2 className="h-4 w-4" />
            {t("fileUpload.uploaded")}
          </span>
        )}
      </div>

      {value && progress === null && (
        <a href={value} target="_blank" rel="noreferrer" className="truncate text-xs text-slate underline">
          {value}
        </a>
      )}

      {error && <span className="text-sm text-clay">{error}</span>}
    </div>
  );
}
