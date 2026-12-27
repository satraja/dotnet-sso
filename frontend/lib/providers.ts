export const providers = [
  { id: "google", name: "Google" },
  { id: "microsoft", name: "Microsoft" },
] as const;

export type ProviderId = (typeof providers)[number]["id"];

export function providerName(id: string) {
  return providers.find((provider) => provider.id === id)?.name ?? id;
}
