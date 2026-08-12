export function Spinner({ className = "h-6 w-6" }: { className?: string }) {
  return <span className={`inline-block rounded-full border-2 border-ink/20 border-t-ink animate-spin ${className}`} />;
}
