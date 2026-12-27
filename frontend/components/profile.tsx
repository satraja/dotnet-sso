import type { CurrentUser } from "@/lib/api";
import { providerName } from "@/lib/providers";

export function Profile({ user }: { user: CurrentUser }) {
  const details = [
    ["Name", user.name ?? "Not provided"],
    ["Email", user.email ?? "Not provided"],
    ["Signed in with", providerName(user.provider)],
  ];
  return (
    <dl className="mt-8 divide-y divide-line border-y border-line">
      {details.map(([label, value]) => (
        <div key={label} className="grid gap-1 py-4 sm:grid-cols-[10rem_1fr]">
          <dt className="text-muted">{label}</dt>
          <dd className="font-medium wrap-anywhere">{value}</dd>
        </div>
      ))}
    </dl>
  );
}
