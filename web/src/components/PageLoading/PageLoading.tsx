import styles from "./PageLoading.module.css";

// Skeleton while a page waits for its data. Not at the root: a loading screen there starts the answer
// before a business page knows its address exists, so an unknown address got status 200 instead of 404
export default function PageLoading() {
    return (
        <main className={styles.main} aria-busy="true" aria-label="Laster">
            <div className={styles.title}/>
            <div className={styles.block}/>
            <div className={styles.block}/>
        </main>
    );
}