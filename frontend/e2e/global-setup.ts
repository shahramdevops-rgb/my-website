import { mockApi } from "./admin-session";

/**
 * Runs once, after the servers are up. `next start` finds the data cache of an earlier run on disk: without this, the
 * first tests could see the projects as the last run left them.
 */
export default async function globalSetup(): Promise<void> {
  const response = await fetch(`${mockApi}/e2e/reset-projects`, { method: "POST" });
  if (!response.ok) throw new Error(`The mock API answered ${response.status} to the reset.`);
}
