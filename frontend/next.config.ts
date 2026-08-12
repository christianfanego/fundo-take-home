import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  devIndicators: false,
  // Proxy API calls to the .NET backend so the browser never needs CORS.
  // /api/* on the Next server is forwarded to the backend on :5199.
  async rewrites() {
    return [
      {
        source: "/api/:path*",
        destination: "http://localhost:5199/api/:path*",
      },
    ];
  },
};

export default nextConfig;
