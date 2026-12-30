// Only the variables below exist: a wrong name is a type error.
interface ViteTypeOptions {
  strictImportMetaEnv: unknown
}

interface ImportMetaEnv {
  readonly VITE_API_ORIGIN: string
  readonly VITE_KEYCLOAK_ORIGIN: string
}
