import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Off on purpose: with it on, a page is sent before its session check finishes, so signed-out
  // visitors get a blank page instead of a real redirect. Revisit if public pages are added.
  cacheComponents: false,
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;
