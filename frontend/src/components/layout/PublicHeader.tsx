import Link from "next/link";
import { Logo } from "./Logo";

export function PublicHeader() {
  return (
    <header className="bg-header-bg px-4 text-header-text">
      <div className="mx-auto flex w-full max-w-6xl items-center py-3">
        <Link href="/" className="rounded-control">
          <Logo />
        </Link>
      </div>
    </header>
  );
}
