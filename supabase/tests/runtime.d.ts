// Minimal host declarations for local TypeScript checking; deployment uses Deno's real host.
declare const Deno: {
  env: { get(name: string): string | undefined };
  serve(handler: (request: Request) => Response | Promise<Response>): unknown;
};
