import type { ProviderId } from "@/lib/providers";

const shapes: Record<ProviderId, { viewBox: string; paths: [fill: string, d: string][] }> = {
  google: {
    viewBox: "0 0 18 18",
    paths: [
      ["#4285F4", "M17.64 9.2c0-.637-.057-1.251-.164-1.84H9v3.481h4.844c-.209 1.125-.843 2.078-1.796 2.717v2.258h2.908c1.702-1.567 2.684-3.874 2.684-6.615z"],
      ["#34A853", "M9 18c2.43 0 4.467-.806 5.956-2.18l-2.908-2.259c-.806.54-1.837.86-3.048.86-2.344 0-4.328-1.584-5.036-3.711H.957v2.332A8.997 8.997 0 009 18z"],
      ["#FBBC05", "M3.964 10.71A5.41 5.41 0 013.682 9c0-.593.102-1.17.282-1.71V4.958H.957A8.996 8.996 0 000 9c0 1.452.348 2.827.957 4.042l3.007-2.332z"],
      ["#EA4335", "M9 3.58c1.321 0 2.508.454 3.44 1.345l2.582-2.58C13.463.891 11.426 0 9 0A8.997 8.997 0 00.957 4.958L3.964 7.29C4.672 5.163 6.656 3.58 9 3.58z"],
    ],
  },
  microsoft: {
    viewBox: "0 0 21 21",
    paths: [
      ["#F25022", "M0 0h10v10H0z"],
      ["#7FBA00", "M11 0h10v10H11z"],
      ["#00A4EF", "M0 11h10v10H0z"],
      ["#FFB900", "M11 11h10v10H11z"],
    ],
  },
};

export function ProviderLogo({ id }: { id: ProviderId }) {
  const { viewBox, paths } = shapes[id];
  return (
    <svg viewBox={viewBox} className="size-5 shrink-0" aria-hidden="true">
      {paths.map(([fill, d]) => (
        <path key={fill} fill={fill} d={d} />
      ))}
    </svg>
  );
}
