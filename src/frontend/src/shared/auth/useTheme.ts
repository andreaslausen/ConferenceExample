import { createContext, useContext } from "react";

export type Theme = "aurora" | "sunrise" | "ocean";

export interface ThemeContextValue {
  theme: Theme;
  setTheme: (theme: Theme) => void;
}

export const ThemeContext = createContext<ThemeContextValue>({
  theme: "ocean",
  setTheme: () => {},
});

export function useTheme() {
  return useContext(ThemeContext);
}
